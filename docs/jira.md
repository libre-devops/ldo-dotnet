# Jira

The Jira page is the Atlassian Cloud site the runbooks record in: whether its API token still
works, an issue looked up by its key, and a search over the issues the account can see. It reads
Jira as your own account, with a token kept in Windows Credential Manager, never in the settings
file.

## The profile and the token

An Atlassian profile in the settings file names the site (its name, such as `contoso`, or its https address) and
the account's email:

```json
{
  "atlassian": {
    "default_profile": "contoso",
    "profiles": {
      "contoso": { "site": "contoso", "email": "someone@contoso.example" }
    }
  }
}
```

Make an API token at id.atlassian.com, under Security, API tokens, and give it on the page. It is
kept as `ldo-dotnet/atlassian/<profile>` in Credential Manager. A token the site refuses is
forgotten at once, so it is never sent again, and **Forget the token** removes it when you
choose.

## Searching

**Search issues** sends a JQL query to `/rest/api/3/search/jql`, as `ldo jira issues` does. It
starts with the issues not done, newest change first:

```text
statusCategory != Done ORDER BY updated DESC
```

Jira refuses a query with no restriction at all, so an empty box sends that one too. What Jira
says about a query it cannot read (a field it does not have, a word where it wanted an operator)
is shown under the box, and the issues found before are kept.

A search reads the first 50, 200 or 1000 issues, chosen on the chips, and says when there are more
than it read: narrow the query, or choose a larger number. Each issue shows its key, summary,
status (grey to do, blue in progress, green done), type, assignee, priority and when it last
changed, in UTC as Jira gives it. Choose one to see it in the card above, with its project,
reporter, labels and when it was made.

**Read projects** lists the projects the account can see, from `/rest/api/3/project/search`, as
`ldo jira projects` does. Choose one to search its issues not done:

```text
project = OPS AND statusCategory != Done ORDER BY updated DESC
```

A project's key is checked before it goes into a query, and a query holding a control character
(a pasted line break) is refused before it is sent.

## What it needs

The account needs Browse Projects on a project to see its issues; a search leaves out what it
cannot see, without saying so, as Jira does. The page reads only: it changes nothing in Jira. What
writes is elsewhere: a runbook's Jira record step and a hunt's results, each as a comment.

## In the demo

The demo's site, `contoso-demo.atlassian.net`, has ten issues in two projects, SOC and OPS. Its
search reads `project`, `status`, `statusCategory`, `labels` and `assignee` (as `currentUser()`
or `EMPTY`) joined by `AND`, with `=` or `!=`, and refuses anything else as Jira refuses a field
it does not have.
