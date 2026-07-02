param location string
param managedEnvironmentName string
param graphHopperAppName string
param photonAppName string
param graphHopperImage string
param photonImage string
param deployPhoton bool = false

var graphHopperStartupProbe = {
  type: 'Startup'
  tcpSocket: {
    port: 8989
  }
  initialDelaySeconds: 60
  periodSeconds: 240
  failureThreshold: 10
  timeoutSeconds: 10
  successThreshold: 1
}

var graphHopperLivenessProbe = {
  type: 'Liveness'
  tcpSocket: {
    port: 8989
  }
  periodSeconds: 30
  failureThreshold: 10
  timeoutSeconds: 5
  successThreshold: 1
}

var graphHopperReadinessProbe = {
  type: 'Readiness'
  tcpSocket: {
    port: 8989
  }
  initialDelaySeconds: 3
  periodSeconds: 10
  failureThreshold: 10
  timeoutSeconds: 5
  successThreshold: 1
}

// Photon downloads ~10 GB before listening on 2322; default ACA probes kill it after ~4 min.
var photonStartupProbe = {
  type: 'Startup'
  tcpSocket: {
    port: 2322
  }
  initialDelaySeconds: 60
  periodSeconds: 240
  failureThreshold: 10
  timeoutSeconds: 10
  successThreshold: 1
}

var photonLivenessProbe = {
  type: 'Liveness'
  tcpSocket: {
    port: 2322
  }
  periodSeconds: 30
  failureThreshold: 10
  timeoutSeconds: 5
  successThreshold: 1
}

var photonReadinessProbe = {
  type: 'Readiness'
  tcpSocket: {
    port: 2322
  }
  initialDelaySeconds: 3
  periodSeconds: 10
  failureThreshold: 10
  timeoutSeconds: 5
  successThreshold: 1
}

resource environment 'Microsoft.App/managedEnvironments@2024-03-01' existing = {
  name: managedEnvironmentName
}

resource graphHopperApp 'Microsoft.App/containerApps@2024-03-01' = {
  name: graphHopperAppName
  location: location
  properties: {
    managedEnvironmentId: environment.id
    configuration: {
      ingress: {
        external: true
        targetPort: 8989
        transport: 'http'
        allowInsecure: false
      }
    }
    template: {
      containers: [
        {
          name: 'graphhopper'
          image: graphHopperImage
          command: [
            './graphhopper.sh'
          ]
          args: [
            '-c'
            'config-example.yml'
            '-o'
            '/data/graph-cache'
            '-i'
            '/data/region.osm.pbf'
          ]
          env: [
            {
              name: 'JAVA_OPTS'
              value: '-Xms2g -Xmx3g'
            }
          ]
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
          probes: [
            graphHopperStartupProbe
            graphHopperLivenessProbe
            graphHopperReadinessProbe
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

resource photonApp 'Microsoft.App/containerApps@2024-03-01' = if (deployPhoton) {
  name: photonAppName
  location: location
  properties: {
    managedEnvironmentId: environment.id
    configuration: {
      ingress: {
        external: true
        targetPort: 2322
        transport: 'http'
        allowInsecure: false
      }
    }
    template: {
      containers: [
        {
          name: 'photon'
          image: photonImage
          env: [
            {
              name: 'REGION'
              value: 'usa'
            }
            {
              name: 'UPDATE_STRATEGY'
              value: 'DISABLED'
            }
            {
              name: 'UPDATE_INTERVAL'
              value: '720h'
            }
          ]
          resources: {
            cpu: json('2.0')
            memory: '4Gi'
          }
          volumeMounts: [
            {
              volumeName: 'photon-data'
              mountPath: '/photon/data'
            }
          ]
          probes: [
            photonStartupProbe
            photonLivenessProbe
            photonReadinessProbe
          ]
        }
      ]
      scale: {
        minReplicas: 1
        maxReplicas: 1
      }
      volumes: [
        {
          name: 'photon-data'
          storageType: 'AzureFile'
          storageName: 'photon-fileshare'
        }
      ]
    }
  }
}

output graphHopperUrl string = 'https://${graphHopperApp.properties.configuration.ingress.fqdn}'
output photonUrl string = deployPhoton ? 'https://${photonApp!.properties.configuration.ingress.fqdn}' : ''
