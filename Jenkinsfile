pipeline {
  agent { docker { image 'mcr.microsoft.com/dotnet/sdk:8.0' } }
  environment { DOTNET_CLI_TELEMETRY_OPTOUT = '1' }
  stages {
    stage('Restore') { steps { sh 'dotnet restore' } }
    stage('Build')   { steps { sh 'dotnet build --no-restore -c Release' } }
    stage('Test')    { steps { sh 'dotnet test --no-build -c Release --logger "trx;LogFileName=results.trx"' } }
    stage('Publish') { steps { sh 'dotnet publish src/FleetScheduler.Web -c Release -o out --no-build' } }
  }
  post { always { archiveArtifacts artifacts: 'out/**', allowEmptyArchive: true } }
}
