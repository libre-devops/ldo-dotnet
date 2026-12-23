output "secret_ends" {
  description = "When the secret ends."
  value       = time_offset.secret_ends.rfc3339
}

output "vault_name" {
  description = "The vault's name, for a profile's vaults or the Expiry page's Key vaults box."
  value       = local.vault_name
}
