# Conditional Access demo for a test tenant

The Conditional Access page lists a tenant's policies, and a new test tenant has none. This makes
one, using
[libre-devops/group/azuread](https://registry.terraform.io/modules/libre-devops/group/azuread/latest)
and [libre-devops/terraform-azuread-conditional-access](https://github.com/libre-devops/terraform-azuread-conditional-access)
(pinned to a commit, as it has no release yet):

- a named location, `Blocked countries`, of the countries in `blocked_countries` (Russia, `RU`, by
  default);
- a policy, `Block sign-ins from blocked countries`, that blocks every user signing in from them to
  any app;
- an emergency access group, `sg-ldo-demo-break-glass`, which the module leaves out of every policy
  it makes. It starts empty: put the tenant's emergency accounts in it.

## Report-only or enforced

The policy is report-only (`enabledForReportingButNotEnforced`) unless `enforce` is on. Microsoft
enforces no Conditional Access policy while a tenant's security defaults are on: Graph refuses an
enabled one with 400 `Security Defaults is enabled in the tenant`. To enforce it, turn security
defaults off first (Entra admin centre: **Overview**, **Properties**, **Manage security
defaults**), and put a policy in their place that asks every user for multifactor
authentication, or the tenant is left with less than it had. Then set `enforce = true`.

The module's check that warns of a policy blocking every user from every app ignores the
policy's locations, so it warns of this one too, which blocks only the blocked countries. It is a
warning, and the apply goes on.

## Running it

The Azure CLI's sign-in can make all of it, as a Global Administrator or Conditional Access
Administrator.

```bash
cd deploy/conditional-access-demo
terraform init -backend-config="path=$HOME/ldo-dotnet-conditional-access-demo.tfstate"
terraform plan
terraform apply
```

Keep the state outside the repository. `terraform destroy` removes everything it made.
