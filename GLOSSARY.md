# AspDeck

A web app for ASP.NET, composed of objects.

The words are those of version 0.7.0, as [docs/adr](docs/adr) decides them. The code has **Ingredient**, **Feature**,
**Purpose**, **Target**, **Place**, **Setting**, **Login**, **Login key**, **Provider**, **Access**, **Role**,
**Middleware**, **Filter**, **Request check**, **Request limit**, **Origin**, **Proxy**, **Health check**, **Description**,
**Personal data**, **HTTP answer**, **Validation rule**, **Request value**, **Outcome**, **Case answer**, **Use case**, **Wish**, **Route group**, **Cycle**, **Turn**, **User**, **Start warning**, **Job**, **Jobs**, **Backlog** and
**Retry** so far.

## Language

**Ingredient**:
One piece an app is put together from, such as its routes, its login or its jobs. Ingredients go together in any order.
_Avoid_: part, component, module, plugin, middleware

**Feature**:
A change to how one **Ingredient** or **Login** works, such as the level of its log. It may hold in one environment alone, such as
development.
_Avoid_: option, setting, flag, extension

**Purpose**:
What an **Ingredient** does for the whole app and only one can do, such as the error handling. An app with two
ingredients for one purpose does not start.
_Avoid_: role, duty, concern

**Target**:
A **Feature** that says where the lines of a log go, such as the console. A log may have several.
_Avoid_: sink, destination, output, provider

**Personal data**:
What tells something about a person, such as a name, an IP address or the path of a request. A `RedactedLog`
keeps that of a request out of the log.
_Avoid_: PII, sensitive data

**Place**:
Where an **Ingredient** acts on the way of a request through the app, such as authentication or the routes. Every
**Ingredient** names its own, and the app runs its ingredients in the order of their places.
_Avoid_: stage, phase, priority, order

**Setting**:
A value an app reads by name, such as the secret of its login. Settings below one name form a section.
_Avoid_: configuration, option, parameter

**Login**:
Checks who you are. ASP.NET calls this authentication. A `Closed` takes one, and the routes inside ask for it.
_Avoid_: auth, sign-in

**Login key**:
Secret that locks and opens the cookies of a **Login**. ASP.NET makes a new one every 90 days and keeps the old ones.
_Avoid_: certificate, password, token

**Provider**:
Service that knows people and vouches for them, such as Microsoft or Keycloak. An `OpenIdLogin` sends a person there.
_Avoid_: identity provider, authority, issuer

**Access**:
Decides which routes you may use. ASP.NET calls this authorization. `EveryoneAccess` comes closest to
`[AllowAnonymous]` of ASP.NET, and keeps every other rule around the route.
_Avoid_: policy, permission, guard

**Role**:
A name for what a **User** may do, such as editor or admin. The **Login** brings it along,
or a function of the app knows it.
_Avoid_: group, right, claim

**Middleware**:
Code that runs on the way of a request to its route. It answers by itself or lets the request through. It acts at a
**Place** for the whole app, or in an `Intercepted` for the routes inside.
_Avoid_: interceptor, behaviour, hook

**Filter**:
**Middleware** right around the function of a route, as an `IEndpointFilter` of ASP.NET. It sees the parameters of the
function and its result.
_Avoid_: endpoint filter, interceptor

**Request check**:
Refuses changes that a browser sends for a website the app does not name, whoever is logged in. Developers know this as CSRF protection, and ASP.NET calls it antiforgery.
_Avoid_: filter, policy

**Request limit**:
Number of requests that a caller may send in a span of time. The caller is a **User**, or an IP address without a
**Login**. It holds for the whole app or for the routes in a `Limited`. ASP.NET calls it rate limiting.
_Avoid_: quota, throttle

**Origin**:
Scheme, host and port of a website, such as `https://shop.example`. A browser names it as the sender of a request.
_Avoid_: domain, site, URL

**Proxy**:
Server that takes the requests of visitors and hands them on to the app, such as nginx. Developers call it a reverse
proxy.
_Avoid_: gateway, load balancer, forwarder

**Health check**:
Tells whether something an app needs works now, such as its disk. The hoster learns at `/health`, or at a path of ours, whether all of them hold.
_Avoid_: probe, heartbeat, monitor

**Description**:
List of the routes of an app or a **Route group** that a tool can read, with the values each one takes and the **Login**
it needs. Its format is OpenAPI, formerly known as Swagger.
_Avoid_: specification, schema, documentation

**HTTP answer**:
What a route sends back to a request, as an object. An app makes it of a function or writes its own, or a package
brings it.
_Avoid_: handler, action, responder

**Validation rule**:
What a value has to keep to, written at its property or parameter, such as `[Range(1, 99)]`. A value that breaks one gets
400.
_Avoid_: constraint, check, validator

**Request value**:
What a route takes from a request for a method, such as its JSON body or a value of its path. An app can write its own.
_Avoid_: input, argument, binding, source

**Outcome**:
One thing that can come of a method, such as the new order or a duplicate. A method with several outcomes returns a
`OneOf`, and the route names an answer for each. A method that returns nothing has none.
_Avoid_: response, union

**Case answer**:
What a route sends for one **Outcome**, such as `Created201` or `NotFound404`. One without a body, such as `NoContent204`, also
answers a method that returns nothing.
_Avoid_: HTTP result, status object

**Use case**:
One thing a user wants of the app, such as ordering tea, as an object that knows nothing about HTTP. The library Eluvion
builds one as a chain of steps.
_Avoid_: service, handler, command

**Wish**:
What a **Use case** takes, such as the new order somebody sends. A route takes it from a
**Request value**, or makes it of one or more.
_Avoid_: input, command, request

**Route group**:
Routes under one path, such as all below `/settings`. It may hold further groups.
_Avoid_: area, section, controller

**User**:
The person or program that is logged in, known by an id that stays the same at every login with the same provider.
_Avoid_: visitor, principal, identity, account

**Cycle**:
Work an app repeats after a fixed pause, such as removing old invitations every ten minutes. The pause begins as the
work ends.
_Avoid_: timer, cron, schedule

**Turn**:
Right of one server to do work that several could do, for a span of time. The app keeps it in a storage that all servers
reach, and developers know it as a lease.
_Avoid_: lock, leader, mutex

**Start warning**:
A line in the log about something that looks wrong as the app starts, such as an unknown HTTPS port. A `StopAtWarnings`
keeps such an app from starting.
_Avoid_: error, hint, notice

**Job**:
One piece of work that waits outside a request and survives a restart, such as a mail to send. The app keeps it.
_Avoid_: task, message, event, queue item

**Jobs**:
An **Ingredient** that does each waiting **Job** of one kind.
_Avoid_: worker, job worker, background service, consumer, processor

**Backlog**:
Storage of an app that keeps each **Job** of one kind until its work is done, and the failed ones for good.
_Avoid_: queue, outbox

**Retry**:
Further try at a **Job** whose work failed, after a pause. A job that a crash cut off runs again without being one.
_Avoid_: attempt, redelivery, repetition
