# Users

The Users page looks someone up in Entra ID and shows, side by side, what `ldo entra
user-groups`, `ldo entra user-roles` and `ldo entra sign-ins` show for them: their account, the
groups they are in, the directory roles they hold or can activate, and their recent sign-ins. It
reads Microsoft Graph, and only reads: nothing on the page changes a user, a group or a role.

## Looking someone up

Type their user principal name, object id or display name and press **Look up** (or Enter). A
guest's name, with its `#EXT#`, works as Entra writes it. A display name has to be the whole
name, and one that more than one person has is refused, naming how many, so that the page never
shows the wrong person: give that person's user principal name or object id instead.

The account card says whether the account can sign in, whether it is a member or a guest, whether
it comes from on-premises Active Directory or was made in Entra ID, and its mail address. A
disabled account is marked in red, and the rail marks the page while one is shown.

Each of the three parts below is read on its own. A part that cannot be read says why in its own
card, and the others still show: a tenant without Entra ID P1 has no sign-in logs to read, and
one without P2 has no PIM eligibility, but the groups still show.

## Groups

Every group the person is in, by name, those they are in through another group included, as
`ldo entra user-groups` lists them. Unlike the CLI, which reads either direct or nested
membership, the page reads both and says which each is: **directly**, or **through a group**.
Each group also says whether its members come from a rule (**dynamic**) or are added
(**assigned**), and whether it is a security group.

## Directory roles

The directory roles the person holds now, those held through a role-assignable group included,
then the roles PIM makes them eligible to activate, with the scope each applies to and when the
eligibility ends. Eligibility given to a group the person is in is not listed, as the CLI does
not list it either: Graph gives it to the group, not the person.

## Sign-ins

The person's sign-ins over the last **24h**, **7d** or **30d**, the newest first, or with
**Failures only** just those that failed, as `ldo entra sign-ins --user` reads them. Each says
when it was, the app, whether it worked (or Entra's error code and why not, in red), the address
it came from and where that is, the device when Entra knows it, and what Conditional Access made
of it. The page reads the newest 200 at most, and says so when there may be more. Changing the
window or the filter reads the sign-ins again, and nothing else.

Graph's sign-in log holds interactive sign-ins only, as the CLI's does: sign-ins a client made
on the person's behalf without them are in the Entra admin centre and in Log Analytics
(`AADNonInteractiveUserSignInLogs`), which the Hunting page can query.

## What it needs

| Part | Permission (delegated) | And |
|---|---|---|
| Looking someone up | `User.Read.All` or `Directory.Read.All` | |
| Groups, and roles held now | `GroupMember.Read.All` or `Directory.Read.All` | |
| Roles they can activate | `RoleEligibilitySchedule.Read.Directory` or `RoleManagement.Read.Directory` | Entra ID P2 |
| Sign-ins | `AuditLog.Read.All` and `Directory.Read.All` | Entra ID P1 or P2, and a role that can read sign-in logs, such as Security Reader, Reports Reader or Global Reader |

A refusal says which of these the read needs, and when Graph says the tenant lacks the licence
for sign-in logs, it says that instead.
