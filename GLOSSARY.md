# AspDeck

A web app for ASP.NET, composed of objects.

## Language

**Part**:
One piece an app is put together from, such as its routes, its login or a worker. Parts go together in any order.
_Avoid_: ingredient, component, module, plugin, middleware

**Place**:
Where a **Part** acts on the way of a request through the app, such as authentication or the routes. Every **Part** names
its own, and the app runs its parts in the order of their places.
_Avoid_: stage, phase, priority, order
