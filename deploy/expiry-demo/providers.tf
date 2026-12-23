# Signs in as whoever the Azure CLI is signed in as, to the subscription it has chosen:
# export ARM_SUBSCRIPTION_ID=$(az account show --query id -o tsv).
provider "azurerm" {
  features {}
}
