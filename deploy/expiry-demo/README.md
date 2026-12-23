# Key Vault demo for a test tenant

The Expiry page lists what ends in the vaults a profile names, and a new test tenant's vaults are
often closed to the computer by their firewall, or empty. This makes one to read, using
[libre-devops/rg/azurerm](https://registry.terraform.io/modules/libre-devops/rg/azurerm/latest),
[libre-devops/keyvault/azurerm](https://registry.terraform.io/modules/libre-devops/keyvault/azurerm/latest)
and [libre-devops/keyvault-secret/azurerm](https://registry.terraform.io/modules/libre-devops/keyvault-secret/azurerm/latest):

- a resource group, `rg-ldo-demo-expiry`;
- a vault, `kv-ldo-demo-` and five characters taken from the subscription, open to every network,
  with access by Azure role, and purge protection off so it can be purged as soon as it is
  destroyed;
- a secret, `demo-api-key`, whose value is made during the apply and kept only in the vault (not
  in the plan or the state), ending `secret_expires_in_days` (14) days after the first apply, so the
  page's first window, 30 days, shows it.

It holds nothing real, which is why it can be open: do not put a real secret in it. The vault
module warns that its firewall does not deny by default (its `network_acls_default_deny` check);
that is meant here, and the apply goes on. Writing the
secret needs Key Vault Administrator or Key Vault Secrets Officer, on the vault or above it, for
whoever applies it; reading it on the Expiry page needs Key Vault Reader or more.

## Running it

You need Terraform 1.17 or later (the azurerm modules need it), and the Azure CLI signed in to the
tenant with the subscription selected.

```bash
cd deploy/expiry-demo
export ARM_SUBSCRIPTION_ID=$(az account show --query id -o tsv)
terraform init -backend-config="path=$HOME/ldo-dotnet-expiry-demo.tfstate"
terraform apply
```

Then put the `vault_name` output in the profile's `vaults`, or in the page's **Key vaults** box. A
standard vault costs nothing while it sits there, and a few pence for every 10,000 reads.
`terraform destroy` removes it, and purges it.
