terraform {
  required_version = ">= 1.17.0, < 2.0.0"

  # Local state. Keep it outside the repository: terraform init -backend-config="path=<file>".
  backend "local" {}

  required_providers {
    azuread = {
      source  = "hashicorp/azuread"
      version = ">= 3.0.0, < 4.0.0"
    }
    azurerm = {
      source  = "hashicorp/azurerm"
      version = ">= 5.0.0, < 6.0.0"
    }
  }
}
