# Both sign in as whoever the Azure CLI is signed in as. azurerm needs the subscription the Azure
# role is made eligible on: export ARM_SUBSCRIPTION_ID=$(az account show --query id -o tsv).
provider "azuread" {}

provider "azurerm" {
  features {}
}
