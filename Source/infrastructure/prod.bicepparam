using './main.bicep'

param environmentName = 'prod'
// The self-hosted cluster's public service account issuer URL (README.md, Kubernetes). Empty until it exists.
param kubernetesOidcIssuer = ''
