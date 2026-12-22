# Something for ldo-dotnet's PIM pages to list and activate on a test tenant: the person made
# eligible, in each of PIM's three areas, for roles that can only read. Nothing is active until
# they activate it. See the README for who can apply it: the Entra and Groups parts need a service
# principal, as the Azure CLI's sign-in can never carry the scopes they need.

data "azuread_client_config" "current" {}
data "azurerm_subscription" "current" {}

locals {
  me            = coalesce(var.principal_object_id, data.azuread_client_config.current.object_id)
  justification = "ldo-dotnet PIM demo: a role to list and activate"
  group         = "sg-${var.prefix}-pim-analysts"
}

# PIM for Entra roles, by the built-in roles' template ids (the same in every tenant), so
# nothing has to activate a directory role, which would need RoleManagement.ReadWrite.Directory.
module "entra_roles" {
  source  = "libre-devops/role-assignment/azuread"
  version = "~> 4.3"

  role_eligibilities = {
    security_reader = {
      principal_object_id = local.me
      role_id             = "5d6b6bb7-de71-4623-b4af-96380a352509" # Security Reader
      justification       = local.justification
    }
    reports_reader = {
      principal_object_id = local.me
      role_id             = "4a5d8f65-41da-4de4-8968-e035b65339cf" # Reports Reader
      justification       = local.justification
    }
  }
}

# PIM for Groups: a security group the person is eligible to be a member of.
module "pim_group" {
  source  = "libre-devops/group/azuread"
  version = "~> 4.1"

  groups = {
    (local.group) = {
      description = "ldo-dotnet PIM demo: the person is eligible for membership."
    }
  }

  eligible_group_assignments = {
    me = {
      group_key       = local.group
      principal_id    = local.me
      assignment_type = "member"
      justification   = local.justification
      duration        = "P${var.eligible_for_days}D"
    }
  }
}

# PIM for Azure roles: Reader on the subscription.
module "azure_roles" {
  source  = "libre-devops/role-assignment/azurerm"
  version = "~> 5.2"

  role_assignments = {
    reader = {
      scope           = data.azurerm_subscription.current.id
      principal_ids   = [local.me]
      role_names      = ["Reader"]
      assignment_type = "pim_eligible"
      justification   = local.justification
      schedule = {
        expiration = { duration_days = var.eligible_for_days }
      }
    }
  }
}
