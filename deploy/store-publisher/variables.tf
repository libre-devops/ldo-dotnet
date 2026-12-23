variable "name" {
  description = "The app registration's display name."
  type        = string
  default     = "my-soc-shift-store-publisher"
}

variable "secret_lifetime" {
  description = "How long the client secret lasts, as a duration such as 8760h (a year)."
  type        = string
  default     = "8760h"
}

variable "rotation" {
  description = "Change this (to the date, say) and apply to make a new client secret, which gets a full lifetime of its own."
  type        = string
  default     = "1"
}
