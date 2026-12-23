output "client_id" {
  description = "The registration's Application (client) ID: MSSTORE_CLIENT_ID."
  value       = module.store_publisher.client_ids[var.name]
}

output "tenant_id" {
  description = "The tenant the registration is in: MSSTORE_TENANT_ID."
  value       = data.azuread_client_config.current.tenant_id
}

output "client_secret" {
  description = "The client secret: MSSTORE_CLIENT_SECRET. Pipe it into gh secret set; never print it."
  sensitive   = true
  value       = module.store_publisher.client_secret_values["${var.name}|github"]
}
