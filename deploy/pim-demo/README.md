# PIM demo data for a test tenant

The PIM page lists only roles you are eligible for or hold. On a new test tenant there are none,
so this makes some, using
[libre-devops/role-assignment/azuread](https://registry.terraform.io/modules/libre-devops/role-assignment/azuread/latest),
[libre-devops/group/azuread](https://registry.terraform.io/modules/libre-devops/group/azuread/latest)
and [libre-devops/role-assignment/azurerm](https://registry.terraform.io/modules/libre-devops/role-assignment/azurerm/latest).
Each is an eligibility, for roles that can only read: nothing is active until you activate it.

| Area | Made | Who can apply it |
|---|---|---|
| Entra roles | Eligible for Security Reader and Reports Reader | A service principal only |
| PIM for Groups | A security group, `sg-ldo-demo-pim-analysts`, and eligible membership of it | The group: anyone below. The eligibility: a service principal only |
| Azure roles | Eligible for Reader on the subscription | Anyone below |

Each eligibility lasts `eligible_for_days` (365, the longest PIM's default settings take).

## Who can apply it

### Signed in through the Azure CLI

A Global Administrator signed in with `az login` can make the group and the Azure role, but not
the Entra role eligibilities or the group eligibility. Microsoft fixes which Microsoft Graph
scopes the Azure CLI's own app can ask for, and these are not among them:

- Graph refuses the requests with 403 `PermissionScopeNotGranted`, naming
  `RoleEligibilitySchedule.ReadWrite.Directory` or `PrivilegedEligibilitySchedule.ReadWrite.AzureADGroup`.
- `az login --scope https://graph.microsoft.com/RoleEligibilitySchedule.ReadWrite.Directory` fails
  with `AADSTS65002`: consent between a Microsoft first-party app and Microsoft Graph has to be
  preauthorised by Microsoft, so no consent in the tenant changes it, a Global Administrator's
  included.

Being Global Administrator does not help: the token's scopes are what Graph checks.

### As a service principal (a pipeline)

A service principal holds application permissions, which the Azure CLI's cap does not touch, so
it can apply all of it. It needs:

- Microsoft Graph application permissions, with admin consent:
  `RoleEligibilitySchedule.ReadWrite.Directory`, `PrivilegedEligibilitySchedule.ReadWrite.AzureADGroup`
  and `Group.ReadWrite.All`;
- User Access Administrator (or Owner) on the subscription, for the Azure role;
- `principal_object_id` set to the person to make eligible, or the service principal makes
  itself eligible.

`RoleEligibilitySchedule.ReadWrite.Directory` lets its holder make anyone eligible for any Entra
role, Global Administrator included. Give it only to a service principal whose federated
credential is bound to one repository's environment with a required reviewer
(`repo:<org>/<repo>:environment:<name>`), never to one an organisation-wide credential trusts,
and run the pipeline by hand (`workflow_dispatch`).

### By hand

The three a service principal is needed for can be added in the Entra admin centre instead:

1. **Roles and admins**: open Security Reader, then **Add assignments**, choose **Eligible**, pick
   the person, and give a justification. The same for Reports Reader.
2. **Groups**: open `sg-ldo-demo-pim-analysts`, then **Privileged Identity Management**, then
   **Add assignments**: role Member, the person, assignment type **Eligible**.

## Running it

You need Terraform 1.17 or later (the azurerm module needs it), and the Azure CLI signed in to the
tenant with the subscription selected.

```bash
cd deploy/pim-demo
export ARM_SUBSCRIPTION_ID=$(az account show --query id -o tsv)
terraform init -backend-config="path=$HOME/ldo-dotnet-pim-demo.tfstate"
terraform plan
terraform apply
```

As with [the app registration](../app-registration/README.md), keep the state outside the
repository. `terraform destroy` removes everything it made.
