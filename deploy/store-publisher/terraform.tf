terraform {
  required_version = ">= 1.9.0, < 2.0.0"

  # Local state, kept outside the repository: terraform init -backend-config="path=<file>". The
  # state holds the client secret, so keep it where only you can read it.
  backend "local" {}

  required_providers {
    azuread = {
      source  = "hashicorp/azuread"
      version = ">= 3.0.0, < 4.0.0"
    }
  }
}
