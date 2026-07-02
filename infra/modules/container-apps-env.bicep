param location string
param environmentName string
@description('When set, reuse an existing Container Apps Environment instead of creating one.')
param existingContainerAppsEnvironmentName string = ''

var createEnvironment = empty(existingContainerAppsEnvironmentName)

resource environmentExisting 'Microsoft.App/managedEnvironments@2024-03-01' existing = if (!createEnvironment) {
  name: existingContainerAppsEnvironmentName
}

resource environment 'Microsoft.App/managedEnvironments@2024-03-01' = if (createEnvironment) {
  name: environmentName
  location: location
  properties: {}
}

output containerAppsEnvironmentName string = createEnvironment ? environment.name : environmentExisting.name
