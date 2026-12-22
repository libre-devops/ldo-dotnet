terraform {
  required_version = ">= 1.9.0, < 2.0.0"

  # Local state, kept outside the repository: init with -backend-config="path=...".
  backend "local" {}

  required_providers {
    azuread = {
      source  = "hashicorp/azuread"
      version = ">= 3.0.0, < 4.0.0"
    }
  }
}
