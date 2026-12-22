output "client_id" {
  description = "The registration's Application (client) ID: the profile's client_id."
  value       = module.app_registration.client_ids[var.name]
}

output "tenant_id" {
  description = "The tenant the registration is in: the profile's tenant_id."
  value       = data.azuread_client_config.current.tenant_id
}
