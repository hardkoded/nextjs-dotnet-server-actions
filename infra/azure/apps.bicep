// The second step of the deployment: a Container Apps environment with two apps. "web" is the
// Next.js app, open to the internet. "api" is the .NET backend, reachable only from inside the
// environment. Deploy registry.bicep first, then push the "web" and "api" images.

@description('The same value as in registry.bicep.')
@minLength(3)
@maxLength(20)
param name string = 'nextdotnet'

param location string = resourceGroup().location

@description('The tag of the "web" and "api" images in the registry. A new tag makes a new revision.')
param tag string

@description('The secret the Next.js server sends to the backend with every action.')
@secure()
@minLength(32)
param sharedSecret string

@description('Replicas of the Next.js app that are always running. 0 saves money and adds a cold start.')
@minValue(0)
param webMinReplicas int = 1

resource registry 'Microsoft.ContainerRegistry/registries@2023-07-01' existing = {
  name: '${name}${uniqueString(resourceGroup().id)}'
}

resource pullIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: '${name}-pull'
}

resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: '${name}-logs'
  location: location
  properties: { sku: { name: 'PerGB2018' } }
}

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' = {
  name: '${name}-env'
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logs.properties.customerId
        sharedKey: logs.listKeys().primarySharedKey
      }
    }
  }
}

var identity = {
  type: 'UserAssigned'
  userAssignedIdentities: { '${pullIdentity.id}': {} }
}
var registries = [{ server: registry.properties.loginServer, identity: pullIdentity.id }]
var secrets = [{ name: 'dotnet-actions-secret', value: sharedSecret }]
var secretVariable = { name: 'DOTNET_ACTIONS_SECRET', secretRef: 'dotnet-actions-secret' }

// A preview API version: the generally available ones do not have runtime.dotnet yet.
resource api 'Microsoft.App/containerApps@2025-10-02-preview' = {
  name: '${name}-api'
  location: location
  identity: identity
  properties: {
    environmentId: environment.id
    configuration: {
      // Internal ingress: only apps in this environment can call it.
      ingress: { external: false, targetPort: 8080 }
      registries: registries
      secrets: secrets
      // Container Apps keeps the ASP.NET Core Data Protection keys, so a sign-in cookie stays
      // valid across restarts, revisions and replicas.
      runtime: { dotnet: { autoConfigureDataProtection: true } }
    }
    template: {
      containers: [
        {
          name: 'api'
          image: '${registry.properties.loginServer}/api:${tag}'
          env: [{ name: 'PORT', value: '8080' }, secretVariable]
          resources: { cpu: json('0.25'), memory: '0.5Gi' }
        }
      ]
      // The demo keeps its todos in memory, so it runs exactly one replica. An app that keeps its
      // state in a database can scale out.
      scale: { minReplicas: 1, maxReplicas: 1 }
    }
  }
}

resource web 'Microsoft.App/containerApps@2025-01-01' = {
  name: '${name}-web'
  location: location
  identity: identity
  properties: {
    environmentId: environment.id
    configuration: {
      ingress: { external: true, targetPort: 3000 }
      registries: registries
      secrets: secrets
    }
    template: {
      containers: [
        {
          name: 'web'
          image: '${registry.properties.loginServer}/web:${tag}'
          env: [
            // HTTPS: the ingress redirects HTTP, and the runtime does not follow redirects.
            { name: 'DOTNET_ACTIONS_URL', value: 'https://${api.properties.configuration.ingress.fqdn}' }
            secretVariable
          ]
          resources: { cpu: json('0.5'), memory: '1Gi' }
        }
      ]
      scale: { minReplicas: webMinReplicas, maxReplicas: 3 }
    }
  }
}

output webUrl string = 'https://${web.properties.configuration.ingress.fqdn}'
