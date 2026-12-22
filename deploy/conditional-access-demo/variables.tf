variable "prefix" {
  description = "Put in the name of the group this makes."
  type        = string
  default     = "ldo-demo"
}

variable "blocked_countries" {
  description = "Countries (ISO 3166-1 alpha-2 codes) no one can sign in from."
  type        = list(string)
  default     = ["RU"]
}

variable "enforce" {
  description = "Enforce the policy, rather than only report what it would do. Needs the tenant's security defaults off."
  type        = bool
  default     = false
}
