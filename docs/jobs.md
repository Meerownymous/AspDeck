# Jobs

This page has the details of work that survives a restart. A [cycle](cycles.md) repeats work, and a job is done once.

## Send a mail for each order

> **Ada:** As a user, I want a mail for my order, also if the shop restarts right after it.\
> **Dev:** As a developer, I want to store the order and its mail together, so none is without the other.

A route that sends the mail itself loses it if the app stops in between. We store a job beside the order, and
`Jobs` do it:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Post("/orders", (Order order) => orders.Add(order))),
    // mails is an IBacklog<Mail> and smtp an object of our own.
    new Jobs<Mail>(
        "mails",
        mails,
        (mail, cancel) => smtp.Send(mail, cancel)
    )
)
```

AspDeck asks for due jobs as soon as the app has started. It does those of one kind one after another, or [several at once](#do-several-jobs-at-once). If there are none, it asks
again after five seconds. A function with `cancel` may have another pause behind it:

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
| the app stops during the work | the work gets a signal, and the app waits for it by its `ShutdownTimeout`. If it throws, the job runs again after the start, and no try counts |
| the work returns although it got the signal | the job counts as done |
| the app crashes during the work, or before the end is stored | the job runs again after the start |
| the work throws | the log has a warning, the others go on, and the job runs again after [a growing pause](#choose-the-tries-of-a-failed-job) |
| the work throws at the last try, by default the 14th | the log has an error, and the job stays stored as failed |
| the storage is down as AspDeck asks | the log has an error, and AspDeck asks again after the pause, or once a running job ends |
| the storage is down as AspDeck ends or postpones a job | the log has an error, and AspDeck tells the storage again after the pause. No other job of this kind begins until then |
| the app stops while the storage is down | AspDeck tells it once more. If that fails, the job runs again after the start |
| the app runs on two servers | both may do the same job, unless they [take turns](#share-the-jobs-among-several-servers) |
| the pause between two questions is below a millisecond or above 49 days | the app [does not start](adr/0002-an-app-put-together-wrong-does-not-start.md) |

**A job may run twice.** A mail can arrive twice if the app crashes, or stops without its storage, right after
the work. Work that must happen once hands an id of the job on, so the other side knows it again. Payment services call it an idempotency key.

The log has the name of the `Jobs` and the exception. It leaves out what is in a job, for a mail has an address in it. An
exception of ours should leave it out too.

An app may have several `Jobs`, each for one kind, and slow invoices hold up no mail:

```csharp
new Jobs<Mail>("mails", mails, mail => smtp.Send(mail)),
new Jobs<Invoice>("invoices", invoices, invoice => printer.Print(invoice))
```

### Give the work as a function

The function gives a `Task` or a `ValueTask`, or does its work before it returns, as `printer.Print` may above.

| The function | What we write |
| --- | --- |
| gives a `ValueTask` with a result | `async mail => await smtp.Send(mail)` |
| takes `cancel` and gives a `ValueTask` | `(mail, cancel) => smtp.Send(mail, cancel).AsTask()` |

A lambda that drops a `Task` stops the build, for a mail that fails after its job has ended would be lost:

```csharp
new Jobs<Mail>("mails", mails, mail => { smtp.Send(mail); })
```

```
DECK1002_DroppedTask: Nobody waits for this 'Task', so the work counts as done too early.
Await it in an async function.
```

Work that nobody should wait for says so: `_ = smtp.Send(mail);`.

## Do several jobs at once

> **Ada:** As a user, I want my mail soon, also if a thousand others order at the same time.\
> **Dev:** As a developer, I want to send four mails at once, and a mail that hangs holds up no other.

```csharp
new Jobs<Mail>("mails", mails, mail => smtp.Send(mail)).AtOnce(4)
```

**The order is not kept.** A mail may overtake an older one. Without `.AtOnce(…)` the jobs run one after another, in
their order.

| What happens | What AspDeck does |
| --- | --- |
| a job is slow | the others go on, also those that came later |
| no new job is due while some run | AspDeck asks again as soon as one ends, or after the pause |
| a job throws | the others go on, and it [waits for its next try](#choose-the-tries-of-a-failed-job) |
| the storage is down as AspDeck ends or postpones a job | the running jobs go on, and their ends are stored later. No other one begins until then |
| the app stops, or the server loses [its turn](#share-the-jobs-among-several-servers) | each running job gets the signal, and AspDeck waits for all of them |
| the number is zero or below | the app [does not start](adr/0002-an-app-put-together-wrong-does-not-start.md) |
| the jobs have two `.AtOnce(…)` | the last one counts |

AspDeck asks the backlog while jobs run, and leaves out those that equal a running one. A record of an id and
texts equals its copy, and one with a list or an array in it does not. AspDeck notices that, runs no job twice at once, and
begins new jobs only once the whole list is done. A hanging job then holds up the others.

AspDeck makes one call to the backlog at a time. The work itself runs on several threads, so `smtp` has to allow that.
Work without a `Task` blocks a thread for each job, so its number stays small.

The feature behind the smart is `new Parallelism(4)`, in `AspDeck.Feature`.
[ADR 0053](adr/0053-jobs-may-run-several-at-once.md) has the reasons.

## Choose the tries of a failed job

> **Ada:** As a user, I want my mail an hour later if the mail server is down, but I never want to pay twice.\
> **Dev:** As a developer, I want to say for each kind of job how often it is tried.

A failed job gets 14 tries. The first pause is a minute, and each one is twice as long as the one before, up to a day. The
last try comes about 3.4 days after the first, so a mail server may be down over a weekend. `.WithRetries(…)` takes other
pauses, from `AspDeck.Retry`:

```csharp
new Jobs<Payment>("payments", payments, payment => bank.Pay(payment))
    .WithRetries(new SingleTry())
```

| The pauses | How often a job is tried |
| --- | --- |
| `new GrowingPauses()` | 14 times, the default |
| `new GrowingPauses(TimeSpan.FromMinutes(1), 10)` | ten times, the last one about eight and a half hours after the first |
| `new GrowingPauses(TimeSpan.FromSeconds(5), 4)` | four times, after at least 5, 10 and 20 seconds. No pause grows beyond a day |
| `new EndlessTries()` | until it succeeds. The pauses grow to about four hours and stay there |
| `new EndlessTries([TimeSpan.FromMinutes(5)])` | until it succeeds, every five minutes. The last pause of a list repeats |
| `new SingleTry()` | once |
| `[TimeSpan.FromMinutes(1), TimeSpan.FromHours(1)]` | three times. Any `IEnumerable<TimeSpan>` fits |

The exception can decide too. A bank that is down may answer later, and a declined card stays declined:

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
| a job fails for the third time | it waits for the third pause, whatever the exceptions before were |
| a new version of the app allows fewer tries | a job beyond them gets one more try, and fails for good if that throws |
| the function throws, or the next pause is below a millisecond or above 49 days | the log has an error for it and one for the job, which stays stored as failed |
| a job has endless tries | each failure is a warning in the log, and none is an error |
| the jobs have two `.WithRetries(…)` | the last one counts |

**A single try ends at a failure that the app sees.** If the app crashes during the payment, or the stop cuts it off,
nobody knows whether the bank has the money. The job then runs again, also with a `SingleTry`. A timeout leaves the same
doubt, and there the job fails. So a payment always hands on [an id of the job](#send-a-mail-for-each-order), and the bank takes it once.

`new Retries(…)` is the feature behind the smart, in `AspDeck.Feature`. It can hold at our own desk alone:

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

> **Ada:** As a user, I want one mail for my order, however many servers the shop has.\
> **Dev:** As a developer, I want to switch off a server, and another one goes on with the mails.

```csharp
new Jobs<Mail>(
    "mails",
    mails,
    (mail, cancel) => smtp.Send(mail, cancel),
    new PostgresTurns(database)
)
```

The turns also stand behind a pause. `.WithTurns(new PostgresTurns(database))` behind the jobs does the same, also for
those with [a clock](#grow). If jobs get turns twice, the last ones count.

The servers take turns, by [the same `ITurns` as a cycle](cycles.md#keep-the-turns-in-a-database). The server that has the
turn asks for due jobs, does them and gives the turn back. The others ask again after five seconds. The name tells the
turns apart, so no two `Jobs` share one.

| What happens | What AspDeck does |
| --- | --- |
| two servers ask at once | one of them does the jobs, and the other one waits |
| a server stops | it gives the turn back, and another one goes on when it asks next. If it cannot, the turn ends within a minute |
| a server crashes | another one does its jobs a minute later at most, when it asks next |
| a job takes longer than a minute | the server takes its turn again each 20 seconds, and the others wait |
| the storage of the turns is down as a server asks | the log has an error, no job runs, and the server asks again |
| two questions in a row fail during a job, or another server has the turn | the job gets the signal of a stop, no try counts, and the other jobs wait for the next turn |
| the storage of the jobs is down as a server ends a job | it keeps the turn and tells the storage again, and the others wait |
| the turn is lost after the work of a job | the server still tells the storage that the job is done |

**One server at a time does the mails**, so they keep their order, unless they run [several at once](#do-several-jobs-at-once). A second server takes over, and does not make them
faster. Mails and invoices have a turn each, so two servers may do them side by side.

**A job can still run twice**: after a crash, if its work ignores the signal, or if a server loses its turn in an outage of
the storage. So it hands on [an id](#send-a-mail-for-each-order).

## Keep the jobs in a database

AspDeck has the interface `IBacklog`, and the app has the storage. In Postgres it is one table:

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

The order and its mail go into one transaction, so the database keeps both or none:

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

An `IBacklog` over another storage keeps these promises:

| Promise | Without it |
| --- | --- |
| `DueJobs` gives no job that ended, failed or waits for its next try | AspDeck does it again at once, without end |
| it gives a few jobs at a time, the longest waiting first | the memory holds all of them, and an old job waits for new ones |
| with `.AtOnce(…)`, it still gives the running jobs, and more jobs than run at once | a hanging job holds up the others, or fewer jobs run than could |
| it gives each job once | with `.AtOnce(…)`, a job may run twice at once, if its copies are not equal |
| `End`, `Postpone` and `Fail` return once the change is stored | a restart does a finished job again |
| each of them may come twice for one job, and the second call succeeds | after a lost answer of the storage, AspDeck does no other job of this kind |
| each of them throws if the storage is down, also after a time without an answer | AspDeck waits for it, and the log says nothing |

For a test, the package `AspDeck.Testing` has [a backlog in memory](tests.md#test-a-job).

`SELECT * FROM mails WHERE failed_at IS NOT NULL` shows the failed ones. This gives them all their tries again:

```sql
UPDATE mails
SET failed_at = NULL, failed_tries = 0, due_at = now()
WHERE failed_at IS NOT NULL;
```

## Send a daily mail to many customers

> **Ada:** As a user, I want the tea of the day each morning, once, also if the shop crashed at night.\
> **Dev:** As a developer, I want a thousand mails to survive a crash in the middle.

If a crash cuts off a cycle that sends the mails itself, nobody knows which mails were sent. So the cycle stores a job
for each customer, and `Jobs` send the mails. A job ends once its mail is sent:

```csharp
// dailyMails is an object of our own.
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

**The cycle runs every ten minutes, and the database allows one mail a day for each customer.** A cycle with a pause of
a day and [turns](cycles.md#take-turns-on-several-servers) would wait until the next day after a crash.

The mails wait in [the table `mails`](#keep-the-jobs-in-a-database), and its backlog deletes a sent mail. So a second
table notes which customer has a mail for which day:

```sql
CREATE TABLE daily_mails (
    customer_id uuid,
    day date,
    PRIMARY KEY (customer_id, day)
);
```

One statement fills both tables, so the database keeps all of its rows or none. Our table `customers` has an `id uuid`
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

`RETURNING` gives only the customers whose row is new, so the others get no second mail. `gen_random_uuid()` needs
Postgres 13 or later.

The cycle stores the mails between 08:00 and about 08:10 in Berlin. Without the line with `08:00` it stores them right
after midnight. `Jobs` then send them one after another, or [several at once](#do-several-jobs-at-once).

| What happens | What comes of the mails |
| --- | --- |
| the app crashes while it stores them | the database has all of them or none. If it has none, the first run after the start stores them |
| the app crashes while it sends them | the remaining mails go out after the start |
| the app is off at 08:00 and starts at noon | the cycle stores them at noon |
| the app is off from 08:00 to midnight | that day has no mails |
| two servers run the cycle at once | the key allows one row for each customer and day, so nobody gets a second mail. The cycle needs no turns, and the `Jobs` still [take turns](#share-the-jobs-among-several-servers) |
| a customer joins at noon | the next run stores a mail for this customer, about ten minutes later at most |
| a mail fails at its last try | it stays stored as failed, and no run stores it again for that day |
| the mail server is down for two days | the mails of both days go out once it is back. With [fewer tries](#choose-the-tries-of-a-failed-job) an old mail fails earlier |
| a new order comes while they go out | its mail waits behind them. A table and `Jobs` of their own for the daily mails keep the order mails fast |

**A mail may still go out twice, as [any job](#send-a-mail-for-each-order) may**: if the app crashes after the
mail is sent and before its job ends, for example. The second mail has the same id.

The notes of past days may go at any time:

```sql
DELETE FROM daily_mails WHERE day < current_date - 7;
```

## Grow

As the app grows, the jobs get a name and what they need:

```csharp
public sealed class MailDelivery(
    IBacklog<Mail> mails,
    ISmtp smtp
) : IngredientEnvelope(
    new Jobs<Mail>(
        "mails",
        mails,
        (mail, cancel) => smtp.Send(mail, cancel)
    )
);
```

An app then lists `new MailDelivery(mails, smtp)`. `Jobs` also take a `TimeProvider` behind their pause, so [a test
waits for no pause](tests.md#test-a-failed-job).
