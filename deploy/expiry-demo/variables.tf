variable "location" {
  description = "The Azure region the resource group and the vault go in."
  type        = string
  default     = "uksouth"
}

variable "prefix" {
  description = "Starts every name made here."
  type        = string
  default     = "ldo-demo"

  validation {
    condition     = can(regex("^[a-z][a-z0-9-]{1,9}$", var.prefix))
    error_message = "prefix must be 2 to 10 lower-case letters, digits or hyphens, starting with a letter, so the vault's name stays within 24 characters."
  }
}

variable "secret_expires_in_days" {
  description = "How many days from the first apply the secret ends: within 30, the Expiry page's first window shows it."
  type        = number
  default     = 14

  validation {
    condition     = var.secret_expires_in_days >= 1
    error_message = "secret_expires_in_days must be 1 or more."
  }
}
