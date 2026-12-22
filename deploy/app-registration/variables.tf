variable "name" {
  description = "Display name of the app registration."
  type        = string
  default     = "ldo-dotnet"
}

variable "write_permissions" {
  description = "Also ask for, and consent to, the permissions behind the app's writes: changing incidents, activating and approving PIM roles in Entra and for Groups, and Defender indicators. Off by default, so the registration can only read."
  type        = bool
  default     = false
}
