# A vault's name is the start of its address, so it is unique across Azure: five characters taken
# from the subscription make it so, and are known when planning, as the vault module's keys must be.
data "azurerm_client_config" "current" {}

locals {
  rg_name    = "rg-${var.prefix}-expiry"
  vault_name = "kv-${var.prefix}-${substr(sha1("${data.azurerm_client_config.current.subscription_id}/${var.prefix}"), 0, 5)}"
}

# The end date, fixed at the first apply so a later plan does not move it.
resource "time_offset" "secret_ends" {
  offset_days = var.secret_expires_in_days
}

module "rg" {
  source  = "libre-devops/rg/azurerm"
  version = "~> 5.1"

  resource_groups = [{ name = local.rg_name, location = var.location }]
}

# Open to every network, for a demo: the vault holds nothing real. Access is by Azure role (Key
# Vault Administrator or Key Vault Secrets Officer for the one who applies this, Key Vault Reader
# to list it), and it can be purged as soon as it is destroyed.
module "keyvault" {
  source  = "libre-devops/keyvault/azurerm"
  version = "~> 5.1"

  resource_group_id = module.rg.ids[local.rg_name]
  location          = var.location

  key_vaults = {
    (local.vault_name) = {
      purge_protection_enabled   = false
      soft_delete_retention_days = 7
      network_acls = {
        default_action = "Allow"
      }
    }
  }
}

# The value is made during the apply and kept nowhere but the vault: not in the plan, not in state.
module "secrets" {
  source  = "libre-devops/keyvault-secret/azurerm"
  version = "~> 5.1"

  key_vault_id = module.keyvault.ids[local.vault_name]

  secrets = {
    "demo-api-key" = {
      generate        = true
      content_type    = "API key"
      expiration_date = time_offset.secret_ends.rfc3339
    }
  }
}
