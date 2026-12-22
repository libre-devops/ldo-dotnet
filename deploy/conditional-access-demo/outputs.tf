output "break_glass_group" {
  description = "The emergency access group every policy here leaves out."
  value       = local.break_glass
}

output "enforced_policies" {
  description = "The policies this enforces."
  value       = module.conditional_access.enforced_policies
}
