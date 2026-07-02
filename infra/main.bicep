@description('Peaceful Routes Azure infrastructure')
param location string = resourceGroup().location
param environmentName string = 'dev'
param baseName string = 'peacefulroutes'
param graphHopperImage string = 'ghcr.io/graphhopper/graphhopper:latest'
param photonImage string = 'codingkiwi/mapstack-photon:1.0.3'

var uniqueSuffix = uniqueString(resourceGroup().id)
var namePrefix = '${baseName}-${environmentName}-${uniqueSuffix}'

module appInsights 'modules/app-insights.bicep' = {
  name: 'appInsights'
  params: {
    location: location
    name: '${namePrefix}-ai'
  }
}

module keyVault 'modules/key-vault.bicep' = {
  name: 'keyVault'
  params: {
    location: location
    name: take('${namePrefix}-kv', 24)
  }
}

module acr 'modules/container-registry.bicep' = {
  name: 'acr'
  params: {
    location: location
    name: take(replace('${namePrefix}acr', '-', ''), 50)
  }
}

module storage 'modules/storage.bicep' = {
  name: 'storage'
  params: {
    location: location
    name: take(replace('${namePrefix}st', '-', ''), 24)
  }
}

module containerApps 'modules/container-apps.bicep' = {
  name: 'containerApps'
  params: {
    location: location
    environmentName: '${namePrefix}-cae'
    graphHopperAppName: '${namePrefix}-gh'
    photonAppName: '${namePrefix}-photon'
    graphHopperImage: graphHopperImage
    photonImage: photonImage
    fileShareName: 'graphhopper-data'
    storageAccountName: storage.outputs.storageAccountName
    storageAccountKey: storage.outputs.storageAccountKey
  }
}

module functionApp 'modules/function-app.bicep' = {
  name: 'functionApp'
  params: {
    location: location
    name: '${namePrefix}-func'
    appInsightsConnectionString: appInsights.outputs.connectionString
    graphHopperBaseUrl: containerApps.outputs.graphHopperUrl
    photonBaseUrl: containerApps.outputs.photonUrl
    keyVaultName: keyVault.outputs.name
  }
}

module staticWebApp 'modules/static-web-app.bicep' = {
  name: 'staticWebApp'
  params: {
    location: location
    name: '${namePrefix}-swa'
    functionAppName: functionApp.outputs.name
  }
}

output functionAppName string = functionApp.outputs.name
output staticWebAppName string = staticWebApp.outputs.name
output graphHopperUrl string = containerApps.outputs.graphHopperUrl
output appInsightsConnectionString string = appInsights.outputs.connectionString
output containerRegistryLoginServer string = acr.outputs.loginServer
