# AspDeck

AspDeck lets you build a web app for ASP.NET from objects.

These are the words of version 0.7.0. We decided on them in [docs/adr](docs/adr). The code already uses **Ingredient**,
**Feature**, **Purpose**, **Target**, **Place**, **Setting**, **Login**, **Login key**, **API key**, **Provider**,
**Access**, **Role**, **Middleware**, **Filter**, **Request check**, **Request limit**, **Origin**, **Proxy**, **Health check**,
**Description**, **Personal data**, **HTTP answer**, **Validation rule**, **Request value**, **Outcome**,
**Case answer**, **Usual answer**, **Use case**, **Wish**, **Route group**, **Cycle**, **Fixed times**, **Turn**, **User**, **Start warning**, **Job**,
**Jobs**, **Backlog** and **Retry**.

## Language

**Ingredient**:
One thing that an app is made of, such as its routes, its login or its jobs. You can list ingredients in any order.
_Avoid_: part, component, module, plugin, middleware

**Feature**:
A change to how one **Ingredient** or **Login** works, such as the level of its log. You can limit it to one
environment, such as development.
_Avoid_: option, setting, flag, extension

**Purpose**:
Something that only one **Ingredient** can do for the whole app, such as the error handling. If two ingredients have the
same purpose, the app doesn't start.
_Avoid_: role, duty, concern

**Target**:
A **Feature** that says where the lines of a log go, such as the console. A log can have several targets.
_Avoid_: sink, destination, output, provider

**Personal data**:
Anything that tells you something about a person, such as a name, an IP address or the path of a request. A
`RedactedLog` keeps the personal data of a request out of the log.
_Avoid_: PII, sensitive data

**Place**:
The point at which an **Ingredient** acts while a request goes through the app, such as authentication or the routes.
Every **Ingredient** says what its place is, and the app runs its ingredients in the order of their places.
_Avoid_: stage, phase, priority, order

**Setting**:
A value that an app reads by its name, such as the secret of its login. Settings that share the start of their name form
a section.
_Avoid_: configuration, option, parameter

**Login**:
Checks who you are. ASP.NET calls this authentication. You give a login to a `Closed`, and the routes inside ask for it.
_Avoid_: auth, sign-in

**Login key**:
Secret that encrypts and decrypts the cookies of a **Login**. ASP.NET makes a new one every 90 days and keeps the old
ones.
_Avoid_: certificate, password, token

**API key**:
Secret that a program sends with each request to log in. The setting with the name of the program has it.
_Avoid_: token, access key, login key

**Provider**:
Service that knows people and confirms who they are, such as Microsoft or Keycloak. An `OpenIdLogin` sends you there to
log in.
_Avoid_: identity provider, authority, issuer

**Access**:
Decides which routes you may use. ASP.NET calls this authorization. `EveryoneAccess` is close to `[AllowAnonymous]` of
ASP.NET, but all other rules around the route still apply.
_Avoid_: policy, permission, guard

**Role**:
A name for what a **User** may do, such as editor or admin. It comes from the **Login**, or a function of the app looks
it up.
_Avoid_: group, right, claim

**Middleware**:
Code that a request passes before it gets to its route. It can answer the request itself or let it through. It acts at a
**Place** for the whole app, or in an `Intercepted` for the routes inside.
_Avoid_: interceptor, behaviour, hook

**Filter**:
**Middleware** that runs directly around the function of a route. In ASP.NET it is an `IEndpointFilter`. It sees the
parameters of the function and its result.
_Avoid_: endpoint filter, interceptor

**Request check**:
Refuses a change if a browser sends it from a website that the app doesn't allow, even if you are logged in. Developers
know this as CSRF protection, and ASP.NET calls it antiforgery.
_Avoid_: filter, policy

**Request limit**:
How many requests a caller may send in a certain time. The caller is a **User**, or an IP address if there is no
**Login**. The limit is for the whole app or for the routes in a `Limited`. ASP.NET calls this rate limiting.
_Avoid_: quota, throttle

**Origin**:
Scheme, host and port of a website, such as `https://shop.example`. A browser sends it along, so the app knows which
website a request comes from.
_Avoid_: domain, site, URL

**Proxy**:
Server that receives the requests of visitors and passes them on to the app, such as nginx. Developers call it a reverse
proxy.
_Avoid_: gateway, load balancer, forwarder

**Health check**:
Tells you whether something that the app needs is working right now, such as its disk. The hoster asks at `/health`, or
at a path you choose, whether all checks pass.
_Avoid_: probe, heartbeat, monitor

**Description**:
List of the routes of an app or a **Route group**, in a form that tools can read. It shows which values each route takes
and which **Login** it needs. Its format is OpenAPI, formerly known as Swagger.
_Avoid_: specification, schema, documentation

**HTTP answer**:
An object that creates what a route sends back to a request. You can make one from a function, write your own class, or
get one from a package.
_Avoid_: handler, action, responder

**Validation rule**:
A rule that a value has to follow, such as `[Range(1, 99)]`. You write it at the property or the parameter. If a value
breaks the rule, the client gets 400.
_Avoid_: constraint, check, validator

**Request value**:
A value that a route reads from a request and passes to a method, such as the JSON body or a part of the path. You can
also write your own.
_Avoid_: input, argument, binding, source

**Outcome**:
One possible result of a method, such as the new order or a duplicate. A method with several outcomes returns a `OneOf`,
and the route has an answer for each of them. A method that returns nothing has no outcome.
_Avoid_: response, union

**Case answer**:
What a route sends for one **Outcome**, such as `Created201` or `NotFound404`. If the method returns nothing, the route
uses a case answer without a body, such as `NoContent204`.
_Avoid_: HTTP result, status object

**Usual answer**:
The **Case answer** that the whole app gives to one kind of outcome, such as 404 to a `NoSuch`. A route can name
another one.
_Avoid_: default answer, global answer

**Use case**:
One thing that a user wants to do with the app, such as ordering tea. It is an object that knows nothing about HTTP.
With the library Eluvion you build it as a chain of steps.
_Avoid_: service, handler, command

**Wish**:
What a **Use case** takes, such as the new order that somebody sends. A route gets it from a **Request value**, or
builds it from one or more of them.
_Avoid_: input, command, request

**Route group**:
Routes that start with the same path, such as everything below `/settings`. A group can contain other groups.
_Avoid_: area, section, controller

**User**:
The person or program that is logged in. A user has an id, which is the same at every login with the same provider.
_Avoid_: visitor, principal, identity, account

**Cycle**:
Work that an app repeats after a fixed pause or at **Fixed times**, such as removing old invitations every ten minutes.
The pause starts when the work is done.
_Avoid_: timer, cron, schedule

**Fixed times**:
The times at which a **Cycle** runs, such as every Monday at three. You give them as a time of day or as a cron pattern.
_Avoid_: schedule, trigger

**Turn**:
The right of one server to do some work for a certain time, while other servers could do it too. The app keeps the turn
in a storage that all servers can reach. Developers know it as a lease.
_Avoid_: lock, leader, mutex

**Start warning**:
A line in the log about something that looks wrong when the app starts, such as an unknown HTTPS port. If you add
`StopAtWarnings`, an app with such a warning doesn't start.
_Avoid_: error, hint, notice

**Job**:
One piece of work that is done outside a request and survives a restart, such as an email to send. The app stores it
until then.
_Avoid_: task, message, event, queue item

**Jobs**:
An **Ingredient** that does every waiting **Job** of one kind.
_Avoid_: worker, job worker, background service, consumer, processor

**Backlog**:
Storage where your app keeps every **Job** of one kind until its work is done. Failed jobs stay there for good.
_Avoid_: queue, outbox

**Retry**:
Another try at a **Job** after its work failed and a pause has passed. If a crash interrupts a job, the job runs again,
but that doesn't count as a retry.
_Avoid_: attempt, redelivery, repetition
