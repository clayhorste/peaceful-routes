param location string
param environmentName string
param graphHopperAppName string
param photonAppName string
param graphHopperImage string
param photonImage string
param fileShareName string
param storageAccountName string
@secure()
param storageAccountKey string

resource managedEnvironment 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: environmentName
  location: location
  properties: {}
}

resource graphHopperApp 'Microsoft.App/containerApps@2024-03-01' = {
  name: graphHopperAppName
  location: location
  dependsOn: [
    storageEnv
  ]
  properties: {
    managedEnvironmentId: managedEnvironment.id
    configuration: {
      ingress: {
        external: false
        targetPort: 8989
        transport: 'http'
      }
    }
    template: {
      containers: [
        {
          name: 'graphhopper'
          image: graphHopperImage
          resources: {
            cpu: json('2.0')
            memory: '4Gi'
          }
          volumeMounts: [
            {
              volumeName: 'graphhopper-data'
              mountPath: '/data'
            }
          ]
        }
      ]
      scale: {
        minReplicas: 1
        maxReplicas: 1
      }
      volumes: [
        {
          name: 'graphhopper-data'
          storageType: 'AzureFile'
          storageName: 'graphhopper-fileshare'
        }
      ]
    }
  }
}

resource photonApp 'Microsoft.App/containerApps@2024-03-01' = {
  name: photonAppName
  location: location
  properties: {
    managedEnvironmentId: managedEnvironment.id
    configuration: {
      ingress: {
        external: false
        targetPort: 2322
        transport: 'http'
      }
    }
    template: {
      containers: [
        {
          name: 'photon'
          image: photonImage
          env: [
            {
              name: 'MANAGED'
              value: 'false'
            }
            {
              name: 'COUNTRY'
              value: 'us'
            }
          ]
          resources: {
            cpu: json('1.0')
            memory: '2Gi'
          }
        }
      ]
      scale: {
        minReplicas: 1
        maxReplicas: 1
      }
    }
  }
}

resource storageEnv 'Microsoft.App/managedEnvironments/storages@2024-03-01' = {
  parent: managedEnvironment
  name: 'graphhopper-fileshare'
  properties: {
    azureFile: {
      accountName: storageAccountName
      accountKey: storageAccountKey
      shareName: fileShareName
      accessMode: 'ReadWrite'
    }
  }
}

output graphHopperUrl string = 'https://${graphHopperApp.properties.configuration.ingress.fqdn}'
output photonUrl string = 'https://${photonApp.properties.configuration.ingress.fqdn}'
