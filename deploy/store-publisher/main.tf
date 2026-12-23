# The app registration the release workflow signs in to Partner Center as, to send a new package
# of My SOC Shift to the Microsoft Store (the store job in .github/workflows/release.yml). It has
# no API permissions: Partner Center gives it the Manager role on the developer account (Account
# settings, User management, Microsoft Entra applications), a click there and not something
# Terraform can do.

data "azuread_client_config" "current" {}

module "store_publisher" {
  source  = "libre-devops/service-principal/azuread"
  version = "~> 4.2"

  service_principals = {
    (var.name) = {
      description = "Sends My SOC Shift's packages to the Microsoft Store from GitHub Actions."
      notes       = "Managed by Terraform (my-soc-shift deploy/store-publisher). Its secret is MSSTORE_CLIENT_SECRET in the repository's microsoft-store environment."
      owners      = [data.azuread_client_config.current.object_id]

      client_secrets = {
        github = {
          display_name        = "GitHub Actions, microsoft-store environment"
          end_date_relative   = var.secret_lifetime
          rotate_when_changed = { rotation = var.rotation }
        }
      }
    }
  }
}
