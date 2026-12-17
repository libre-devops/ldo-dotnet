# Conditional Access

The Conditional Access page lists the tenant's Conditional Access policies, as `ldo entra
ca-policies` does: who and what each applies to, what it requires, and what it does to the
session. It reads Microsoft Graph (`/v1.0/identity/conditionalAccess/policies`), and only reads:
nothing on the page makes, changes or turns off a policy.

## What it needs

- Reading the policies needs `Policy.Read.All`, and Entra ID P1 in the tenant. The Azure CLI's
  sign-in does not carry it, as the CLI's help says too: give the profile a browser sign-in with
  an app registration that has it (see [Profiles](profiles.md)).
- Naming what a policy holds is a help, not a need, and each kind of name is read on its own:
  users and groups with `Directory.Read.All`, roles with `RoleManagement.Read.Directory`, apps
  with `Application.Read.All`, and named locations with `Policy.Read.All`. A kind that cannot be
  read is said under the policy, and its ids are shown as they are.

Graph takes one Conditional Access request a second from a tenant, and the app keeps to that
(see [Differences](differences.md#requests)): the first policy chosen after a read may take a
second longer.

## Reading them

**Load policies** reads every policy, following Graph's pages, and lists them by name. What is
read is then shown without reading again:

- **All** states, or only those **Runtime**, in **Report-only** or **Off**.
- The filter keeps the policies holding every word typed, in their name, state, who and what
  they apply to, what they require or their session controls.

Each policy shows its state (green when on, amber in report-only, grey when off), its name, who
it applies to and the apps, what it requires, and when it was last changed. Who and what are
given in short, as words where the policy uses them (All users, Guests and external users, Office
365, Microsoft admin portals) and as counts of ids where it names them: "All users, 2 excluded".
Grants are joined by "and" when the policy needs all of them and "or" when one will do.

A policy changed in the last week has its time in amber, and the rail marks the page while any
has. A Conditional Access policy changed without warning is worth a look: weakening one is a way
to keep access to a tenant.

## A policy chosen

Choose a policy to see all of it: the users, groups and roles it takes in and leaves out, its
apps or user actions, client apps, platforms, locations, sign-in and user risk levels, device
filter, what it requires, its session controls, when it was made and changed, and its id. The
ids are named as soon as the names are read (a person, a group, a role, an app or a named
location), and names once read are kept, so choosing another policy reads only what is new.
**Copy ID** puts the policy's id on the clipboard. Choosing it again closes it.
