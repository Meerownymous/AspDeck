# AspDeck

A web app for ASP.NET, composed of objects.

## Language

**Ingredient**:
One piece an app is put together from, such as its routes, its login or a worker. Ingredients go together in any order.
_Avoid_: part, component, module, plugin, middleware

**Place**:
Where an **Ingredient** acts on the way of a request through the app, such as authentication or the routes. Every
**Ingredient** names its own, and the app runs its ingredients in the order of their places.
_Avoid_: stage, phase, priority, order
