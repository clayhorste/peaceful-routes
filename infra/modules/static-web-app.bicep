param location string
param name string

resource staticWebApp 'Microsoft.Web/staticSites@2024-04-01' = {
  name: name
  location: location
  sku: {
    name: 'Free'
    tier: 'Free'
  }
  properties: {
    // Deploy frontend via SWA CLI (no GitHub/Azure DevOps integration).
    // Linked Function App backends require Standard SKU; the web app calls the API directly.
    provider: 'None'
    buildProperties: {
      skipGithubActionWorkflowGeneration: true
    }
  }
}

output name string = staticWebApp.name
output defaultHostname string = staticWebApp.properties.defaultHostname
