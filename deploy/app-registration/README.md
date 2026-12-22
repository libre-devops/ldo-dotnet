# App registration for the browser sign-in

Terraform that makes the app registration a profile with `"auth": "interactive"` signs in as (see
[Profiles](../../docs/profiles.md#a-browser-sign-in-with-an-app-registration)), using
[libre-devops/service-principal/azuread](https://registry.terraform.io/modules/libre-devops/service-principal/azuread/latest):

- one tenant only, a public client with the redirect `http://localhost`, and no secret or
  certificate: the app signs in as you and never holds one;
- every delegated read permission in the Profiles table, with admin consent for every user;
- with `write_permissions = true`, the write ones as well: `SecurityIncident.ReadWrite.All`,
  `RoleAssignmentSchedule.ReadWrite.Directory`, `PrivilegedAssignmentSchedule.ReadWrite.AzureADGroup`
  and Defender for Endpoint's `Ti.ReadWrite`, which the Indicators page needs even to read, as
  Defender has no delegated permission that only reads indicators;
- you, the person applying it, as the registration's owner.

Every permission is delegated, so the app can do no more than the person signed in.

## Making it

You need Terraform 1.9 or later, the Azure CLI signed in to the tenant, and to be a Global
Administrator or a Privileged Role Administrator there (granting admin consent needs one of
them).

```bash
az login --tenant <tenant id>
az account show                      # check it is the tenant you mean
cd deploy/app-registration
terraform init -backend-config="path=$HOME/ldo-dotnet-app-registration.tfstate"
terraform plan
terraform apply
terraform output client_id           # the profile's client_id
terraform output tenant_id           # the profile's tenant_id
```

The state is kept in a local file. Put it outside the repository, as above, and keep it: it is
Terraform's only record of what it made. A run of `terraform plan` afterwards should say there
are no changes.

Then add the profile to the settings file:

```json
{ "tenant_id": "<tenant_id>", "auth": "interactive", "client_id": "<client_id>" }
```

## Variables

| Name | Default | What it does |
|---|---|---|
| `name` | `ldo-dotnet` | The registration's display name |
| `write_permissions` | `false` | Also ask for and consent to the permissions behind the app's writes |

Turning `write_permissions` on, or off again, changes the registration in place.
