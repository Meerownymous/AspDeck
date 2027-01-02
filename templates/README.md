# AspDeck.Templates

AspDeck.Templates adds an `AGENTS.md` to a project that uses [AspDeck](https://www.nuget.org/packages/AspDeck). A coding
agent reads this file before it writes code, so it knows how an app with AspDeck looks. The package needs .NET 10.

```bash
dotnet new install AspDeck.Templates
```

## A whole project

```bash
dotnet new web -n TodoApp
cd TodoApp
dotnet add package AspDeck
# Writes AGENTS.md into the folder of the project.
dotnet new aspdeck-agents
```

## Parts

| You want | Command |
| --- | --- |
| the file in the root of your project | `dotnet new aspdeck-agents` |
| to keep the `AGENTS.md` you already have | `dotnet new aspdeck-agents --output docs/aspdeck`, and a link to the new file in yours |
| a newer version of the template | `dotnet new update` |

## Rules

| What | Rule |
| --- | --- |
| an `AGENTS.md` that is already there | The command stops with an error and changes nothing. |
| the version | The template describes the `AspDeck` with the same version number. Install both in the same version. |
| the style of the app | The agent asks you once whether the build should check it, and writes your answer into the file. |
| [Eluvion](https://www.nuget.org/packages/Eluvion) | The examples are plain C#. One section is about use cases of Eluvion, and you can delete it. |

## Links

- [The AGENTS.md that you get](https://github.com/Meerownymous/AspDeck/blob/main/templates/aspdeck-agents/AGENTS.md)
- [A guide for a first app](https://github.com/Meerownymous/AspDeck/blob/main/README.md)
- [The rules for the style of an app](https://github.com/Meerownymous/AspDeck/blob/main/src/AspDeck.Snippers/README.md)
