cd "C:\Users\Talita\Documents\GitHub\rubendrgit\backend-rest-app\AppConfig"
call dotnet build -c Release
cd "C:\Users\Talita\Documents\GitHub\rubendrgit\backend-rest-app\AppGateway"
call dotnet build -c Release
cd "C:\Users\Talita\Documents\GitHub\rubendrgit\backend-rest-app\AppServices\OrderServices"
call dotnet build -c Release
cd "C:\Users\Talita\Documents\GitHub\rubendrgit\backend-rest-app\AppServices\ProductServices"
call dotnet build -c Release