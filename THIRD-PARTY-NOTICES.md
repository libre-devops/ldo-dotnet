# Third-party notices

My SOC Shift (ldo-dotnet) is under the MIT licence ([LICENSE](LICENSE)). It includes one piece of code it did
not write, which comes under its own licence.

## Kusto.Language

Microsoft's parser and checker for the Kusto Query Language, the one behind Microsoft's own KQL
editors. The Hunting page uses it to check a query as it is typed, but only once the person turns
on **Check queries with Microsoft's KQL parser** in Settings: it is off until then, and the app's
own checks are used instead.

- **Source:** [github.com/microsoft/Kusto-Query-Language](https://github.com/microsoft/Kusto-Query-Language),
  at commit `fcb378e16c7cea8371e48856f621c77fb8d56e0e` (3 December 2026). It is the submodule
  `external/kusto-query-language`, and `external/Kusto.Language` builds it with the app as
  Microsoft's own project file does. The files Microsoft's build writes with T4 templates are
  written at build time by Microsoft's own generators from the same repository
  (`external/Kusto.Generate`). Nothing of Microsoft's is changed.
- **Licence:** the Apache License 2.0. Copyright (c) Microsoft Corporation. The full text is in
  `external/kusto-query-language/LICENSE`, ships beside the app as
  `licenses/Kusto.Language/LICENSE.txt`, and can be read in Settings before the parser is turned
  on. Turning it on means accepting that licence for it.
- **Not the NuGet package:** Microsoft also publishes the parser as the
  `Microsoft.Azure.Kusto.Language` package, under the Azure Data Explorer SDK licence terms
  rather than Apache 2.0. Those terms ask more (among other things, that whoever passes the
  software on indemnifies Microsoft, and they allow the software to collect data and send it to
  Microsoft). The app does not use that package, so those terms are not the ones it comes under.
- **What it sends:** nothing. Its source has no code that reaches the network, starts a process,
  reads the environment or writes a file. That was checked at the commit above, and is checked
  again whenever the commit is moved (AI.md says how).
