# ASP.NET Multi Tenancy

Example application for multi tenancy.

Getting started:
```
dotnet run
curl -H "X-Tenant: acme"   http://localhost:5000/notes
curl -H "X-Tenant: globex" http://localhost:5000/notes

curl -X POST http://localhost:5000/tenants/initech
curl http://localhost:5000/initech/notes
```
