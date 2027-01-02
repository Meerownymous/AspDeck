# Jobs

This page is about work that survives a restart. A [cycle](cycles.md) repeats its work, and a job is done once.

## Send an email for each order

> **Ada:** As a user, I want an email for my order, even if the shop restarts right after it.\
> **Dev:** As a developer, I want to store the order and its email together, so we never have one without the other.

If a route sends the email itself, the email is lost when the app stops in between. So we store a job together with the
order, and `Jobs` does the work:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Post("/orders", (Order order) => orders.Add(order))),
    // mails is an IBacklog<Mail>, and smtp is an object you write.
    new Jobs<Mail>(
        "mails",
        mails,
        (mail, cancel) => smtp.Send(mail, cancel)
    )
)
```

AspDeck asks for due jobs as soon as the app has started. It does the jobs of one kind one after another, or [several at
once](#do-several-jobs-at-once). If there are none, it asks again after five seconds. If your function takes `cancel`,
you can set another pause after it:

```csharp
new Jobs<Mail>(
    "mails",
    mails,
    (mail, cancel) => smtp.Send(mail, cancel),
    TimeSpan.FromSeconds(1)
)
```

| What happens | What AspDeck does |
| --- | --- |
| the work is done | the job ends, and it never runs again |
| the app stops during the work | the work gets a signal, and the app waits for it until the `ShutdownTimeout` is over. If the work throws, the job runs again after the next start, and this doesn't count as a try |
| the work returns even though it got the signal | the job counts as done |
| the app crashes during the work, or before the end is stored | the job runs again after the next start |
| the work throws | AspDeck logs a warning and goes on with the other jobs. The failed job runs again after [a growing pause](#choose-how-often-a-failed-job-is-retried) |
| the use case in `.Taking(…)` returns a [refusal](#let-a-use-case-do-the-work), such as an `Unavailable` | the same as if the work throws |
| the work throws on the last try, by default the 14th | AspDeck logs an error, and the job stays stored as failed |
| the storage is down when AspDeck asks for jobs | AspDeck logs an error and asks again after the pause, or when a running job ends |
| the storage is down when AspDeck ends or postpones a job | AspDeck logs an error and tells the storage again after the pause. Until that works, it starts no other job of this kind |
| the app stops while the storage is down | AspDeck tells the storage once more. If that fails, the job runs again after the next start |
| the app runs on two servers | both may do the same job, unless they [take turns](#share-the-jobs-among-several-servers) |
| the pause between two questions is below a millisecond or above 49 days | the app [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md) |

**A job may run twice.** An email can arrive twice if the app crashes right after the work, or if it stops then and
can't reach its storage. If something must happen only once, send an id of the job along, so the other side recognizes
it. Payment services call this an idempotency key.

The log shows the name of the `Jobs` and the exception. It doesn't show what is in a job, because an email contains an
address, for example. Keep such data out of your own exceptions too.

If a use case returns a refusal, the log only shows its class.

An app can have several `Jobs`, one for each kind of job. That way, slow invoices don't delay any emails:

```csharp
new Jobs<Mail>("mails", mails, mail => smtp.Send(mail)),
new Jobs<Invoice>("invoices", invoices, invoice => printer.Print(invoice))
```

### Give the work as a function

The function returns a `Task` or a `ValueTask`. It can also do its work before it returns, as `printer.Print` may do
above.

| Your function | What you write |
| --- | --- |
| returns a `ValueTask` with a result | `mail => smtp.Send(mail).AsTask()` |
| takes `cancel` and returns a `ValueTask` | `(mail, cancel) => smtp.Send(mail, cancel).AsTask()` |

If a lambda drops a `Task`, your code doesn't compile. Otherwise the job would end too early, and an email that fails
after that would be lost:

```csharp
new Jobs<Mail>("mails", mails, mail => { smtp.Send(mail); })
```

```
DECK1002_DroppedTask: Nobody waits for this 'Task', so the work counts as done too early.
Await it in an async function.
```

If nobody needs to wait for the work, say so in the code: `_ = smtp.Send(mail);`.

### Let a use case do the work

With the package [`AspDeck.Eluvion`](use-cases.md), a use case does each job. The function in `.Taking(…)` makes its wish
from the job:

```csharp
new Jobs<Mail>(
    "mails",
    mails,
    new Sending(smtp)
        .Taking((Mail mail) => new(mail.To, mail.Text))
)
```

If the job is the wish already, write `.Taking((Mail mail) => mail)`.

| What the use case returns | What AspDeck does |
| --- | --- |
| an `IRefusal`, alone or in a `OneOf` | it logs a warning with the class of the refusal, and [tries the job again](#choose-how-often-a-failed-job-is-retried) |
| anything else | the job ends |

AspDeck can't tell if a refusal is final. A job that gets a `NoSuch` or an `Unacceptable` has 14 tries too, and then stays
stored as failed. If another try never helps, add `.WithRetries(new SingleTry())`.

**AspDeck only sees a refusal behind `.Taking(…)`.** In every other form, a refused job ends without a log entry, and the
email is lost:

| Form | What to do |
| --- | --- |
| `new Sending(smtp).Yield`, or a lambda that calls it | use `.Taking(…)` |
| your own function that returns a refusal, such as `mail => mailbox.Send(mail)` | let it throw an exception instead |

## Do several jobs at once

> **Ada:** As a user, I want my email soon, even if a thousand others order at the same time.\
> **Dev:** As a developer, I want to send four emails at once, and if one hangs, the others still go out.

```csharp
new Jobs<Mail>("mails", mails, mail => smtp.Send(mail)).AtOnce(4)
```

**The jobs may finish in a different order.** A newer email may go out before an older one. Without `.AtOnce(…)`, the
jobs run one after another, in their order.

| What happens | What AspDeck does |
| --- | --- |
| a job is slow | it goes on with the others, even with those that came later |
| no new job is due while some are running | it asks again as soon as one ends, or after the pause |
| a job throws | it goes on with the others, and the failed job [waits for its next try](#choose-how-often-a-failed-job-is-retried) |
| the storage is down when AspDeck ends or postpones a job | the running jobs go on, and AspDeck stores later how they ended. Until then, it starts no other job |
| the app stops, or the server loses [its turn](#share-the-jobs-among-several-servers) | each running job gets the signal, and AspDeck waits for all of them |
| the number is zero or below | the app [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md) |
| the jobs have two `.AtOnce(…)` | the last one counts |

AspDeck asks the backlog for more while jobs are running, and skips every job that equals a running one. This works for
a record with an id and texts, because it equals its copy. A record with a list or an array in it doesn't equal its
copy. AspDeck notices that and still never runs a job twice at once. But then it only starts new jobs when the whole
list is done, so a hanging job delays the others.

AspDeck makes one call to the backlog at a time. The work itself runs on several threads, so `smtp` has to be safe for
that. If your work doesn't return a `Task`, each job blocks a thread, so choose a small number.

The feature behind this smart is `new Parallelism(4)`, in `AspDeck.Feature`. You can read the reasons in [ADR
0053](adr/0053-jobs-may-run-several-at-once.md).

## Choose how often a failed job is retried

> **Ada:** As a user, I want my email an hour later if the mail server is down, but I never want to pay twice.\
> **Dev:** As a developer, I want to choose for each kind of job how often it is tried.

A failed job gets 14 tries. The first pause is a minute long. Each further pause is twice as long as the one before, up
to a day. The last try comes about 3.4 days after the first, so a mail server can be down for a whole weekend. With
`.WithRetries(…)` you choose other pauses, from `AspDeck.Retry`:

```csharp
new Jobs<Payment>("payments", payments, payment => bank.Pay(payment))
    .WithRetries(new SingleTry())
```

| The pauses | How often a job is tried |
| --- | --- |
| `new GrowingPauses()` | 14 times, the default |
| `new GrowingPauses(TimeSpan.FromMinutes(1), 10)` | ten times, the last one about eight and a half hours after the first |
| `new GrowingPauses(TimeSpan.FromSeconds(5), 4)` | four times, with pauses of at least 5, 10 and 20 seconds. No pause gets longer than a day |
| `new EndlessTries()` | until it succeeds. The pauses grow to about four hours and stay there |
| `new EndlessTries([TimeSpan.FromMinutes(5)])` | until it succeeds, every five minutes. If you give a list, its last pause repeats |
| `new SingleTry()` | once |
| `[TimeSpan.FromMinutes(1), TimeSpan.FromHours(1)]` | three times. You can use any `IEnumerable<TimeSpan>` |

You can also decide by the exception. If the bank is down, it may work again later, but a declined card stays declined:

```csharp
new Jobs<Payment>("payments", payments, payment => bank.Pay(payment))
    .WithRetries(failure =>
        failure is CardDeclinedException
            ? new SingleTry()
            : new GrowingPauses()
    )
```

| What happens | What AspDeck does |
| --- | --- |
| a job fails for the third time | it waits for the third pause, whatever the earlier exceptions were |
| a new version of the app allows fewer tries | a job that already had more gets one more try. If that throws, the job fails for good |
| your function throws, or the next pause is below a millisecond or above 49 days | AspDeck logs one error for this and one for the job, which stays stored as failed |
| a job has endless tries | AspDeck logs each failure as a warning and never as an error |
| the jobs have two `.WithRetries(…)` | the last one counts |

**A `SingleTry` only counts failures that the app sees.** If the app crashes or stops in the middle of a payment, nobody
knows whether the bank has the money. The job then runs again, even with a `SingleTry`. After a timeout you don't know
it either, but in that case the job fails. So always send [an id of the job](#send-an-email-for-each-order) with a
payment, and the bank takes the money only once.

The feature behind this smart is `new Retries(…)`, in `AspDeck.Feature`. With it, you can use other pauses only on your
own machine:

```csharp
new Jobs<Mail>(
    "mails",
    mails,
    mail => smtp.Send(mail),
    new Retries(new SingleTry())
        .InDevelopment()
)
```

## Share the jobs among several servers

> **Ada:** As a user, I want one email for my order, no matter how many servers the shop has.\
> **Dev:** As a developer, I want to switch off a server, and another one goes on with the emails.

```csharp
new Jobs<Mail>(
    "mails",
    mails,
    (mail, cancel) => smtp.Send(mail, cancel),
    new PostgresTurns(database)
)
```

If you set a pause, the turns come after it. You can also write `.WithTurns(new PostgresTurns(database))` after the
jobs. It does the same and also works for jobs with [a clock](#grow). If you give jobs turns twice, the last ones count.

The servers take turns with [the same `ITurns` as a cycle](cycles.md#keep-the-turns-in-a-database). The server that has
the turn asks for due jobs, does them and gives the turn back. The others ask again after five seconds. AspDeck tells
the turns apart by name, so give each of your `Jobs` a different one.

| What happens | What AspDeck does |
| --- | --- |
| two servers ask at once | one of them does the jobs, and the other one waits |
| a server stops | it gives the turn back, and another server goes on when it asks next. If the server can't give it back, the turn ends within a minute |
| a server crashes | its turn ends after a minute at most. Then the next server that asks does its jobs |
| a job takes longer than a minute | the server renews its turn every 20 seconds, and the others wait |
| the storage of the turns is down when a server asks | AspDeck logs an error, no job runs, and the server asks again |
| a server fails to renew its turn twice in a row during a job, or another server has the turn | the job gets the signal to stop, and this doesn't count as a try. The other jobs wait for the next turn |
| the storage of the jobs is down when a server ends a job | the server keeps the turn and tells the storage again, and the others wait |
| the server loses the turn after the work of a job is done | it still tells the storage that the job is done |

**Only one server at a time sends the emails.** So they go out in order, unless you run [several at
once](#do-several-jobs-at-once). A second server can take over, but it doesn't make them faster. Emails and invoices
each have their own turn, so two servers can do them at the same time.

**A job can still run twice.** This happens after a crash, if the work ignores the signal, or if a server loses its turn
because the storage is down. So send [an id](#send-an-email-for-each-order) along.

## Keep the jobs in a database

AspDeck has the interface `IBacklog`, and your app provides the storage. In Postgres, you need one table:

```sql
CREATE TABLE mails (
    id uuid PRIMARY KEY,
    address text NOT NULL,
    content text NOT NULL,
    failed_tries integer NOT NULL DEFAULT 0,
    due_at timestamptz NOT NULL DEFAULT now(),
    failed_at timestamptz
);

CREATE INDEX due_mails ON mails (due_at, id) WHERE failed_at IS NULL;
```

We save the order and its email in one transaction, so the database stores both or neither:

```csharp
public sealed record Order(Guid Id, string Address, string Product);

public sealed class PostgresOrders(NpgsqlDataSource database) : IOrders
{
    public async Task Add(Order order, CancellationToken cancel = default)
    {
        await using var connection = await database.OpenConnectionAsync(cancel);
        await using var transaction = await connection.BeginTransactionAsync(cancel);
        await using var command =
            new NpgsqlCommand(
                """
                INSERT INTO orders (id, address, product)
                VALUES (@id, @address, @product);

                INSERT INTO mails (id, address, content)
                VALUES (@id, @address, 'Thank you for: ' || @product)
                """,
                connection,
                transaction
            );
        command.Parameters.AddWithValue("id", order.Id);
        command.Parameters.AddWithValue("address", order.Address);
        command.Parameters.AddWithValue("product", order.Product);
        await command.ExecuteNonQueryAsync(cancel);
        await transaction.CommitAsync(cancel);
    }
}
```

The backlog reads and changes the same table:

```csharp
public sealed record Mail(Guid Id, string Address, string Content);

public sealed class PostgresMailBacklog(NpgsqlDataSource database) : IBacklog<Mail>
{
    public async Task<IReadOnlyList<DueJob<Mail>>> DueJobs(
        CancellationToken cancel = default
    )
    {
        await using var command =
            database.CreateCommand(
                """
                SELECT id, address, content, failed_tries
                FROM mails
                WHERE failed_at IS NULL AND due_at <= now()
                ORDER BY due_at, id
                LIMIT 20
                """
            );
        await using var reader = await command.ExecuteReaderAsync(cancel);
        var mails = new List<DueJob<Mail>>();
        while (await reader.ReadAsync(cancel))
            mails.Add(
                new DueJob<Mail>(
                    new Mail(
                        reader.GetGuid(0),
                        reader.GetString(1),
                        reader.GetString(2)
                    ),
                    reader.GetInt32(3)
                )
            );
        return mails;
    }

    public async Task End(Mail mail, CancellationToken cancel = default)
    {
        await using var command =
            database.CreateCommand("DELETE FROM mails WHERE id = @id");
        command.Parameters.AddWithValue("id", mail.Id);
        await command.ExecuteNonQueryAsync(cancel);
    }

    public async Task Postpone(
        Mail mail,
        int failedTries,
        TimeSpan pause,
        CancellationToken cancel = default
    )
    {
        await using var command =
            database.CreateCommand(
                """
                UPDATE mails
                SET failed_tries = @tries, due_at = now() + @pause
                WHERE id = @id
                """
            );
        command.Parameters.AddWithValue("id", mail.Id);
        command.Parameters.AddWithValue("tries", failedTries);
        command.Parameters.AddWithValue("pause", pause);
        await command.ExecuteNonQueryAsync(cancel);
    }

    public async Task Fail(Mail mail, CancellationToken cancel = default)
    {
        await using var command =
            database.CreateCommand(
                "UPDATE mails SET failed_at = now() WHERE id = @id"
            );
        command.Parameters.AddWithValue("id", mail.Id);
        await command.ExecuteNonQueryAsync(cancel);
    }
}
```

If you write an `IBacklog` for another storage, it has to keep these promises:

| Promise | What happens without it |
| --- | --- |
| `DueJobs` leaves out every job that has ended, has failed or is waiting for its next try | AspDeck does the job again right away, over and over |
| it returns a few jobs at a time and starts with the one that has waited longest | all jobs are in memory at once, and an old job has to wait for new ones |
| with `.AtOnce(…)`, it still returns the running jobs, and it returns more jobs than can run at once | a hanging job delays the others, or fewer jobs run than possible |
| it returns each job once | with `.AtOnce(…)`, a job may run twice at once if its copies are not equal |
| `End`, `Postpone` and `Fail` return after the change is stored | after a restart, a finished job runs again |
| AspDeck can call each of them twice for the same job, and the second call succeeds too | if an answer of the storage gets lost, AspDeck does no other job of this kind |
| each of them throws if the storage is down, or if it doesn't answer for some time | AspDeck keeps waiting, and you see nothing in the log |

For your tests, the package `AspDeck.Testing` has [a backlog in memory](tests.md#test-a-job).

`SELECT * FROM mails WHERE failed_at IS NOT NULL` shows you the failed emails. With this statement, they get all their
tries again:

```sql
UPDATE mails
SET failed_at = NULL, failed_tries = 0, due_at = now()
WHERE failed_at IS NOT NULL;
```

## Send a daily email to many customers

> **Ada:** As a user, I want one email with the tea of the day each morning, even if the shop crashed at night.\
> **Dev:** As a developer, I want to send a thousand emails, and a crash in the middle loses none of them.

Imagine a cycle that sends the emails itself. If the app crashes in the middle, nobody knows which emails were sent. So
our cycle only stores a job for each customer, and `Jobs` sends the emails. A job ends when its email is sent:

```csharp
// dailyMails is an object you write.
new Cycle(
    "tea of the day",
    TimeSpan.FromMinutes(10),
    cancel => dailyMails.AddMissing(cancel)
),
new Jobs<Mail>(
    "mails",
    mails,
    (mail, cancel) => smtp.Send(mail, cancel),
    new PostgresTurns(database)
)
```

**The cycle runs every ten minutes, and the database allows one email a day for each customer.** If the cycle had a
pause of a day and [turns](cycles.md#take-turns-on-several-servers), it would wait until the next day after a crash.

The emails wait in [the table `mails`](#keep-the-jobs-in-a-database), and its backlog deletes an email after it is sent.
So we need a second table. It remembers which customer already has an email for which day:

```sql
CREATE TABLE daily_mails (
    customer_id uuid,
    day date,
    PRIMARY KEY (customer_id, day)
);
```

One statement fills both tables, so the database stores all of the rows or none. Our table `customers` has an `id uuid`
and an `address text NOT NULL`:

```csharp
public sealed class PostgresDailyMails(
    NpgsqlDataSource database
) : IDailyMails
{
    public async Task AddMissing(CancellationToken cancel = default)
    {
        await using var command =
            database.CreateCommand(
                """
                WITH berlin AS (
                    SELECT now() AT TIME ZONE 'Europe/Berlin' AS clock
                ), missing AS (
                    INSERT INTO daily_mails (customer_id, day)
                    SELECT customers.id, berlin.clock::date
                    FROM customers CROSS JOIN berlin
                    WHERE berlin.clock::time >= '08:00'
                    ORDER BY customers.id
                    ON CONFLICT (customer_id, day) DO NOTHING
                    RETURNING customer_id
                )
                INSERT INTO mails (id, address, content)
                SELECT
                    gen_random_uuid(),
                    customers.address,
                    'The tea of the day is ready.'
                FROM missing
                JOIN customers ON customers.id = missing.customer_id
                """
            );
        await command.ExecuteNonQueryAsync(cancel);
    }
}
```

`RETURNING` returns only the customers whose row is new, so nobody else gets a second email. You need Postgres 13 or
later for `gen_random_uuid()`.

The cycle stores the emails between 08:00 and about 08:10 in Berlin. Without the line with `08:00`, it would store them
right after midnight. `Jobs` then sends them one after another, or [several at once](#do-several-jobs-at-once).

| What happens | What happens to the emails |
| --- | --- |
| the app crashes while it stores them | the database has all of them or none. If it has none, the first run after the start stores them |
| the app crashes while it sends them | the remaining emails go out after the start |
| the app is off at 08:00 and starts at noon | the cycle stores them at noon |
| the app is off from 08:00 to midnight | there are no emails for that day |
| two servers run the cycle at once | the key allows one row for each customer and day, so nobody gets a second email. The cycle needs no turns, but the `Jobs` still [take turns](#share-the-jobs-among-several-servers) |
| a customer joins at noon | the next run stores an email for this customer, after about ten minutes at most |
| an email fails on its last try | it stays stored as failed, and no run stores it again for that day |
| the mail server is down for two days | the emails of both days go out when it is back. With [fewer tries](#choose-how-often-a-failed-job-is-retried), an old email fails earlier |
| a new order comes in while they go out | its email has to wait until they are sent. To keep the order emails fast, give the daily emails their own table and their own `Jobs` |

**An email may still go out twice, [like any job](#send-an-email-for-each-order).** This happens, for example, if the app
crashes after it sent the email and before the job ended. The second email has the same id.

You can delete the rows of past days at any time:

```sql
DELETE FROM daily_mails WHERE day < current_date - 7;
```

## Grow

When your app gets more kinds of jobs, add each one to the list of the app. Don't hide them in a class of your own, so
the list shows what the app does outside of a request:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Post("/orders", (Order order) => orders.Add(order))),
    new Jobs<Mail>(
        "mails",
        mails,
        (mail, cancel) => smtp.Send(mail, cancel)
    ),
    new Jobs<Invoice>(
        "invoices",
        invoices,
        invoice => printer.Print(invoice)
    )
)
```

`Jobs` also takes a `TimeProvider` after the pause, so [your tests don't have to wait](tests.md#test-a-failed-job).
