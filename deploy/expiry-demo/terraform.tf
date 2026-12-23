terraform {
  required_version = ">= 1.17.0, < 2.0.0"

  # Local state. Keep it outside the repository: terraform init -backend-config="path=<file>".
  backend "local" {}

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = ">= 5.0.0, < 6.0.0"
    }
    random = {
      # The secret module makes the secret's value with it.
      source  = "hashicorp/random"
      version = ">= 3.7.0, < 4.0.0"
    }
    time = {
      source  = "hashicorp/time"
      version = ">= 0.13.0, < 1.0.0"
    }
  }
}
