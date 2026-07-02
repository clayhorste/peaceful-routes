@description('Peaceful Routes Azure infrastructure')
param location string = resourceGroup().location
param environmentName string = 'dev'
param baseName string = 'peacefulroutes'
param graphHopperImage string = 'israelhikingmap/graphhopper:latest'
param photonImage string = 'rtuszik/photon-docker:latest'
@description('Reuse an existing Container Apps Environment in this region when the subscription quota is already in use.')
param existingContainerAppsEnvironmentName string = ''
@description('When false, only bootstrap shared resources and the Container Apps Environment (no routing apps yet).')
param deployApps bool = true
@description('Deploy self-hosted Photon for geocoding. Azure dev uses Nominatim instead (no 10 GB bootstrap).')
param deployPhoton bool = false

var shortId = take(uniqueString(resourceGroup().id, baseName), 8)
var namePrefix = 'pr-${environmentName}-${shortId}'
var containerAppsEnvironmentName = 'pr-cae-${shortId}'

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

var graphStorageAccountName = toLower('gh${uniqueString(resourceGroup().id, namePrefix)}')

module storage 'modules/storage.bicep' = {
  name: 'storage'
  params: {
    location: location
    name: graphStorageAccountName
  }
}

module containerAppsEnv 'modules/container-apps-env.bicep' = {
  name: 'containerAppsEnv'
  params: {
    location: location
    environmentName: containerAppsEnvironmentName
    existingContainerAppsEnvironmentName: existingContainerAppsEnvironmentName
  }
}

module containerApps 'modules/container-apps.bicep' = if (deployApps) {
  name: 'containerApps'
  params: {
    location: location
    managedEnvironmentName: containerAppsEnv.outputs.containerAppsEnvironmentName
    graphHopperAppName: '${namePrefix}-gh'
    photonAppName: '${namePrefix}-ph'
    graphHopperImage: graphHopperImage
    photonImage: photonImage
    deployPhoton: deployPhoton
  }
}

module functionApp 'modules/function-app.bicep' = if (deployApps) {
  name: 'functionApp'
  params: {
    location: location
    name: '${namePrefix}-func'
    appInsightsConnectionString: appInsights.outputs.connectionString
    graphHopperBaseUrl: containerApps!.outputs.graphHopperUrl
    photonBaseUrl: deployPhoton ? containerApps!.outputs.photonUrl : ''
    geocodingProvider: deployPhoton ? 'Photon' : 'Nominatim'
    keyVaultName: keyVault.outputs.name
  }
}

module staticWebApp 'modules/static-web-app.bicep' = if (deployApps) {
  name: 'staticWebApp'
  params: {
    location: location
    name: '${namePrefix}-swa'
  }
}

output functionAppName string = deployApps ? functionApp!.outputs.name : ''
output graphQlUrl string = deployApps ? functionApp!.outputs.graphQlUrl : ''
output staticWebAppName string = deployApps ? staticWebApp!.outputs.name : ''
output staticWebAppUrl string = deployApps ? 'https://${staticWebApp!.outputs.defaultHostname}' : ''
output graphHopperUrl string = deployApps ? containerApps!.outputs.graphHopperUrl : ''
output photonUrl string = deployApps ? containerApps!.outputs.photonUrl : ''
output containerAppsEnvironmentName string = containerAppsEnv.outputs.containerAppsEnvironmentName
output graphHopperStorageAccount string = storage.outputs.storageAccountName
output appInsightsConnectionString string = appInsights.outputs.connectionString
output containerRegistryLoginServer string = acr.outputs.loginServer
