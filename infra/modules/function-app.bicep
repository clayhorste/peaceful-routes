param location string
param name string
param appInsightsConnectionString string
param graphHopperBaseUrl string
param photonBaseUrl string
param keyVaultName string

var storageAccountName = toLower(take(replace('${name}st', '-', ''), 24))

resource storageAccount 'Microsoft.Storage/storageAccounts@2023-01-01' = {
  name: storageAccountName
  location: location
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
}

resource hostingPlan 'Microsoft.Web/serverfarms@2023-01-01' = {
  name: '${name}-plan'
  location: location
  sku: {
    name: 'Y1'
    tier: 'Dynamic'
  }
  properties: {
    reserved: true
  }
}

resource functionApp 'Microsoft.Web/sites@2023-01-01' = {
  name: name
  location: location
  kind: 'functionapp,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: hostingPlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNET-ISOLATED|8.0'
      appSettings: [
        {
          name: 'AzureWebJobsStorage'
          value: 'DefaultEndpointsProtocol=https;AccountName=${storageAccount.name};EndpointSuffix=${environment().suffixes.storage};AccountKey=${storageAccount.listKeys().keys[0].value}'
        }
        {
          name: 'FUNCTIONS_EXTENSION_VERSION'
          value: '~4'
        }
        {
          name: 'FUNCTIONS_WORKER_RUNTIME'
          value: 'dotnet-isolated'
        }
        {
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: appInsightsConnectionString
        }
        {
          name: 'GraphHopper__BaseUrl'
          value: graphHopperBaseUrl
        }
        {
          name: 'Photon__BaseUrl'
          value: photonBaseUrl
        }
        {
          name: 'Routing__UrbanCorridorKm'
          value: '5'
        }
        {
          name: 'Routing__MaxDeepLinkWaypoints'
          value: '8'
        }
        {
          name: 'KEYVAULT_NAME'
          value: keyVaultName
        }
      ]
      cors: {
        allowedOrigins: ['*']
      }
    }
  }
}

output name string = functionApp.name
output principalId string = functionApp.identity.principalId
