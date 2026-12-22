# The app registration ldo-dotnet signs in as with "auth": "interactive" (docs/profiles.md): a
# public client with a localhost redirect, no secret, and delegated permissions only, so it can
# never do more than the person signed in. Admin consent is granted for every user, which needs
# a Global Administrator or a Privileged Role Administrator to apply it.

data "azuread_client_config" "current" {}

locals {
  # Microsoft Graph, by name: the module looks the ids up and grants admin consent.
  graph_read = [
    "openid",
    "profile",
    "offline_access",
    "User.Read",
    "SecurityIncident.Read.All",               # Incidents
    "SecurityAlert.Read.All",                  # A runbook's alerts from every service
    "ThreatHunting.Read.All",                  # Hunting in Defender XDR, Pivot, Timeline
    "CustomDetection.Read.All",                # Detections
    "CaseManagement.Read.All",                 # Cases
    "Policy.Read.All",                         # Conditional Access
    "User.Read.All",                           # Users, and names in a policy
    "GroupMember.Read.All",                    # Users, and names in a policy
    "Directory.Read.All",                      # Users, and names in a policy
    "AuditLog.Read.All",                       # Users' sign-ins
    "Device.Read.All",                         # Devices in Entra
    "DeviceManagementManagedDevices.Read.All", # Devices in Intune
    "Application.Read.All",                    # Expiry, and apps in a policy
    "RoleManagement.Read.Directory",           # PIM for Entra roles
    "PrivilegedEligibilitySchedule.Read.AzureADGroup",
    "PrivilegedAssignmentSchedule.Read.AzureADGroup",
    "RoleManagementPolicy.Read.AzureADGroup", # PIM for Groups
  ]

  graph_write = [
    "SecurityIncident.ReadWrite.All",                      # Changing incidents
    "RoleAssignmentSchedule.ReadWrite.Directory",          # Activating and approving Entra roles
    "PrivilegedAssignmentSchedule.ReadWrite.AzureADGroup", # Activating and approving for Groups
  ]

  # Other first-party APIs, by their well-known app ids, and the delegated scopes asked of each.
  apis = {
    defender_for_endpoint = {
      client_id = "fc780465-2017-40d4-a0c5-307022471b92" # WindowsDefenderATP
      scopes    = concat(["Machine.Read", "Alert.Read", "Vulnerability.Read"], var.write_permissions ? ["Ti.ReadWrite"] : [])
    }
    azure_service_management = {
      client_id = "797f4846-ba00-4fd7-ba43-dac1f8f63013" # PIM for Azure roles, Defender for Cloud
      scopes    = ["user_impersonation"]
    }
    log_analytics = {
      client_id = "ca7f3f0b-7d91-482c-8e09-c5d840d0eac5" # Hunting in a workspace
      scopes    = ["Data.Read"]
    }
    key_vault = {
      client_id = "cfa8b339-82a2-471a-a3c9-0fc0be7a4093" # Expiry, for a profile's vaults
      scopes    = ["user_impersonation"]
    }
  }
}

data "azuread_service_principal" "api" {
  for_each  = local.apis
  client_id = each.value.client_id
}

module "app_registration" {
  source  = "libre-devops/service-principal/azuread"
  version = "~> 4.2"

  service_principals = {
    (var.name) = {
      description = "ldo-dotnet's browser sign-in: a public client with delegated permissions only."
      notes       = "Managed by Terraform (ldo-dotnet deploy/app-registration). No secret: ldo-dotnet signs in as the person."

      fallback_public_client_enabled = true
      redirect_uris                  = { PublicClient = ["http://localhost"] }
      owners                         = [data.azuread_client_config.current.object_id]

      microsoft_graph_delegated_scopes    = concat(local.graph_read, var.write_permissions ? local.graph_write : [])
      microsoft_graph_grant_admin_consent = true

      api_permissions = {
        for k, v in local.apis : k => {
          api_client_id = v.client_id
          scope_ids     = [for s in v.scopes : data.azuread_service_principal.api[k].oauth2_permission_scope_ids[s]]
        }
      }

      # Admin consent for the other APIs, for every user in the tenant.
      delegated_permission_grants = {
        for k, v in local.apis : k => {
          resource_service_principal_object_id = data.azuread_service_principal.api[k].object_id
          claim_values                         = v.scopes
        }
      }
    }
  }
}
