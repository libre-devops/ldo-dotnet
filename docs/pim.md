# PIM

The PIM page lists your Privileged Identity Management roles in Azure, Entra and PIM for Groups,
read for the profile that is open. Nothing is read until the page asks, and a refresh reads all
three areas side by side; an area that cannot be read says why, and the others are still shown.

On a new test tenant there is nothing to list until you are eligible for something:
[`deploy/pim-demo`](../deploy/pim-demo/README.md) makes some eligibilities in all three areas, for
roles that can only read.

## Tabs

| Tab | What it lists |
| --- | --- |
| Eligible | the roles you can activate, with how each stands now |
| Active | the roles you hold now, activated or assigned outright |
| Pending | your requests still waiting for approval, newest first |

Each tab shows its count: two dots while the first read is under way, a dash when no area could
be read, and otherwise the count of the areas that could, with a tooltip naming the ones left
out. Ctrl+1, Ctrl+2 and Ctrl+3 choose a tab.

Rows are grouped by area, Azure, then Entra, then Groups: roles by name and then scope, and a
group's by the group's name, member before owner.

Click an area's heading (or press Enter or Space on it) to fold its rows away; the heading stays,
with its count, and a second click opens it again. An area folded stays folded on every tab and
after a refresh. Its rows are unticked, and Ctrl+A leaves them out: only what is seen is acted on.

## Filtering

- The filter box (Ctrl+F from anywhere on the page) narrows the rows as you type, with no
  request. Each word must be somewhere in the row: its role, scope, area, state, or a waiting
  request's status or reason, case ignored. Esc clears it.
- The Azure, Entra and Groups chips show and hide an area. Turning the last one off turns the
  other two back on, so the list is never of nothing.
- Permanent only, on the Active tab, keeps the roles with no end date: standing access.
- When anything is filtered out, the line beside the chips says how many of the tab's rows are
  shown, and Clear filters puts everything back.

Each tab keeps its own filter, chips and Permanent only while the app runs.

## A role's details

A click on a row opens its details beside the table: the role's scope and its id, how it is
yours (membership), when it was made eligible and when that ends, and when it became active
and when that ends, in your own time. Its PIM settings are read the first time it is chosen
(and again after a refresh): the longest activation, whether it needs MFA, a reason, a ticket
or approval, who approves, any authentication context, and how long an administrator may
assign it for. Beneath them are the notes the app gives before a request, on what Microsoft
will check that the app cannot. An Entra role at an administrative unit says its settings are
the whole directory's, as PIM keeps one policy there.

On the Pending tab the panel shows the request instead: its action, status, when it was
asked, for how long, its reason, ticket and id. Copy role name and Copy as JSON put those on
the clipboard; Show raw shows the record as the service sent it, which holds ids and names
from the tenant and never a token. The role stays chosen through a refresh.

## Activating and deactivating

Activate or Deactivate on a row opens a request over the page, which is dimmed behind it: it is
checked and planned first, says what it will change, and sends only when you say so, once. Esc
closes it, unless it is being sent. Each role sent for also leaves a note in the corner of the
window.

An activation reads each role's PIM settings as the request opens, as a role's details do. The
duration is chosen on a slider, in half hours from half an hour up to the longest the role
allows, or with several roles the shortest of their longest; it starts at the top, which asks
each role for its own longest. The ticket's number and system are asked for only when a role's
settings want a ticket. A role whose settings cannot be read leaves the duration typed (such as
`2h` or `90m`, or nothing for the longest) and the ticket's fields shown: the plan reads the
settings again, and says what is missing.

## Before a role ends

Once your roles have been read, the app keeps an eye on the ones you activated. Ten minutes
before one ends a note says so, with the time it ends in your own time, and the dot beside PIM
in the list of pages turns amber until it has ended; when it ends, another note says so. Each
note comes once, however often your roles are read again, and a role activated again for longer
gets its notes for its new end. The app only tells you: it never extends or activates a role by
itself.

## Several roles in one request

On the Eligible and Active tabs each row has a tick box. With anything ticked, a bar at the foot
of the page says how many, and its button is the tab's one action on all of them: `Activate 3
roles...` on Eligible, `Deactivate 2 roles...` on Active. Pending has no tick boxes: a request
waiting for approval is not yours to act on here.

| Keys | What they do |
| --- | --- |
| Space | Tick the role with the focus |
| Ctrl+A | Tick every role showing |
| Ctrl+Enter | The bar's button |
| Ctrl+C | Copy the ticked roles as tab-separated text, with a header row, as the table shows them |

What is ticked is what is seen: a role the filter or an area chip hides is unticked, so nothing
is acted on that is not on the screen, and a new tab starts with nothing ticked.

The roles go in one plan, Azure first, then Entra, then groups, in the order listed. One that is
as asked already, or waiting for approval, or assigned outright, or whose activation you sent is
still being set up by PIM (`Activation in progress, skipped`), is left alone. One that cannot
be planned (a role that wants a ticket when none was given) stops the whole plan until it is
left out: each line that would change, or could not be planned, has `Leave out`, and a line
left out has `Put back`. Leaving a role out reads nothing and sends nothing. The send button
says what it will do (`Activate 2 roles`), and above the lines the request says why it cannot
be sent while it cannot: a role that cannot be planned, nothing to change, or more than 20
changes, the most one go makes.

Once sent, the roles sent are unticked, and the roles left out stay ticked for the next go.

## Waiting on you

The Approvals page lists the requests for a role, in every area, that PIM asks you to approve:
Graph's `filterByCurrentUser(on='approver')` for Entra roles and groups, and Resource Manager's
`asApprover()` for Azure roles, keeping those still waiting. Each row says who asked (their name
is read once from Graph, and their id is shown when it cannot be), the role and where, how long
for, and how long ago; the one waiting longest comes first. Choose a row to see everything it
asked for: the reason, the ticket, when it starts and the request's id. The rail marks the page
while anything waits, and it is read as the app opens and on Refresh. An area that cannot be
read says why and leaves the others.

### Approving and denying

Approve and Deny, beside a request's details, decide it. Each asks for a reason, which PIM records
with the decision, then reads the request's approval and shows what will happen before anything
is sent:

- the step assigned to you that is in progress is the one decided, and Approve or Deny sends it
  once;
- a request you already decided the same way sends nothing, and one you decided the other way, or
  whose approval no longer waits on you, says so and sends nothing;
- an approval that cannot be read says why, and nothing is sent.

A plan more than five minutes old is read again rather than sent, and if another approver decided
it in the meantime the send fails saying so. The page is read again after each decision, and the
profile cannot be switched while one is open.

Several can be decided at once, under one reason: tick them (Ctrl+A ticks every one), then Approve
or Deny on the bar under the table. Each request's approval is read and gets its own line of the
plan, and the button says how many will be sent:

- a request that cannot be read (withdrawn since the page was read, say) holds the whole plan
  back until it is left out, so nothing is sent on a guess;
- any request that would be sent can be left out, and put back, before sending;
- no more than 20 are sent in one go;
- they are sent one at a time, each once, and if PIM refuses one the rest are not sent. Each line
  then says what became of its request.

A ticked request stays ticked when the page is read again, for as long as it still waits.

Microsoft has these only outside its stable APIs. Entra roles and groups use Graph beta
(`roleAssignmentApprovals` and `assignmentApprovals`: the approval has the request's id, and the
step is updated with `reviewResult` and `justification`), and Azure roles use Resource Manager's
`roleAssignmentApprovals` stages in api-version `2021-01-01-preview` (the approval is named by the
request's `approvalId`). Graph needs `RoleAssignmentSchedule.ReadWrite.Directory` for Entra roles
and `PrivilegedAssignmentSchedule.ReadWrite.AzureADGroup` for groups.
