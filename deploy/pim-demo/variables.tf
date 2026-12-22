variable "prefix" {
  description = "Start of the demo group's name."
  type        = string
  default     = "ldo-demo"
}

variable "principal_object_id" {
  description = "The user made eligible. Null, the default, is whoever applies this: set it when a service principal applies it, or the service principal is made eligible."
  type        = string
  default     = null
}

variable "eligible_for_days" {
  description = "How long each eligibility lasts. A year is the longest PIM's default settings take."
  type        = number
  default     = 365
}
