# A Conditional Access policy for ldo-dotnet's Conditional Access page to show on a test tenant:
# nobody signs in from the countries in blocked_countries (Russia by default), to any app, apart
# from the members of an emergency access group. Report-only unless enforce is on, as Microsoft
# enforces no Conditional Access policy while the tenant's security defaults are on.

locals {
  break_glass   = "sg-${var.prefix}-break-glass"
  location      = "Blocked countries"
  block_country = "block-sign-ins-from-blocked-countries"
}

# The emergency access group the module leaves out of every policy it makes, so a policy that goes
# wrong cannot lock everyone out. It starts empty: put the tenant's emergency accounts in it.
module "break_glass" {
  source  = "libre-devops/group/azuread"
  version = "~> 4.1"

  groups = {
    (local.break_glass) = {
      description = "Emergency access: every Conditional Access policy from ldo-dotnet's demo leaves its members out."
    }
  }
}

# The module has no release yet, so it is pinned to a commit.
module "conditional_access" {
  source = "git::https://github.com/libre-devops/terraform-azuread-conditional-access.git?ref=90198902b7e0ea30aca3136f712963d7b689d30b"

  break_glass_group_object_ids = values(module.break_glass.group_object_ids)

  named_locations = {
    (local.location) = {
      country = {
        countries_and_regions = var.blocked_countries
      }
    }
  }

  conditional_access_policies = {
    (local.block_country) = {
      display_name = "Block sign-ins from blocked countries"
      state        = var.enforce ? "enabled" : "enabledForReportingButNotEnforced"

      conditions = {
        applications = { included_applications = ["All"] }
        users        = { included_users = ["All"] }
        locations    = { included_location_keys = [local.location] }
      }

      grant_controls = {
        built_in_controls = ["block"]
      }
    }
  }

  # Enforced only on purpose: it blocks only sign-ins from the blocked countries. The module's
  # check that warns of a policy blocking everyone from everything ignores the locations, so it
  # warns of this one too.
  enforcement_acknowledged = var.enforce ? [local.block_country] : []
}
