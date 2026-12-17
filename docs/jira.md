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

## Changing issues

**Change** on the issue shown, or **Change N ticked** for the issues ticked in a search, opens a
form, as `ldo jira assign`, `transition`, `label` and `comment` do between them. Each part is left
as it is unless something is chosen or typed:

- **Assignee**: you, nobody, or someone else by the start of their name or their email, as Jira
  shows it. They are looked for among those who can be given issues in each issue's project; more
  than one match is refused with their names, and an account that can no longer sign in is never
  chosen. An email its owner hides is not found by: use the name.
- **Status**: a status by its name, reached by the transition the issue's workflow has for it from
  where it stands. When none leads there, the line names those it has; when several do, name the
  one to take in the box beside it. A transition whose screen will not go without a field (a
  resolution, say) is left to Jira, where the screen asks for it.
- **Labels**: one word each, with commas or spaces between, matched as written, capitals and all.
  Each is added or taken away on its own, so a label someone else adds meanwhile is kept.
- **Comment**: plain text, each line a paragraph. An issue with a comment saying exactly this
  already does not get a second.

**Review** reads each issue and only what the form needs of it, and shows on each line what
would change, that it is already as asked, or why it cannot be changed. A line can be left out;
nothing is sent while a line that cannot be changed is still in. **Send** then makes each change
as a request of its own, in the order assignee, labels, status, comment, and stops at the first
refusal, leaving the rest unsent. Every request is sent once, and never again if no answer comes
back. At most 20 changes go at once, a plan more than five minutes old is reviewed again, and the
search is run again afterwards. Jira emails an issue's watchers about each change.

## What it needs

The account needs Browse Projects on a project to see its issues; a search leaves out what it
cannot see, without saying so, as Jira does. Changing an issue takes the project's own permission
for it: Assign Issues, Transition Issues, Edit Issues (for labels) or Add Comments. A refusal for
want of one says so.

## In the demo

The demo's site, `contoso-demo.atlassian.net`, has ten issues in two projects, SOC and OPS. Its
search reads `project`, `status`, `statusCategory`, `labels` and `assignee` (as `currentUser()`
or `EMPTY`) joined by `AND`, with `=` or `!=`, and refuses anything else as Jira refuses a field
it does not have.

Its issues change as they are changed, until the app is closed. Its workflow goes To Do, In
Progress, In Review, Done; from In Review two transitions lead to Done (Approve, and Resolve with a
reason, whose screen needs a resolution). Two of its people start with "Sam", one hides their
email, and one can no longer sign in. The account may not edit labels in OPS, so that refusal can
be seen too.
