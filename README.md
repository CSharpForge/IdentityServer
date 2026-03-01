# IdentityServer for .NET 10

This repository contains an updated version of **IdentityServer4** for **.NET 10** — a fully working authentication and authorization framework supporting OAuth2 and OpenID Connect.

> ⚠️ IdentityServer4 itself is no longer maintained in its original form. This fork/updated project targets .NET 10 and continues IdentityServer4‑style features for modern .NET apps. :contentReference[oaicite:0]{index=0}

## Overview

IdentityServer provides:

- OAuth 2.0 and OpenID Connect protocol support  
- Token issuance (JWT/reference tokens)  
- API protection and client authentication  
- ASP.NET Core Identity integration (optional)  
- Custom configuration of clients, resources, and scopes  

This version has been updated **to compile and run on .NET 10** and includes any compatibility fixes relevant to .NET 10.

## Features

✔ Compatible with **.NET 10**  
✔ OpenID Connect & OAuth2 flows  
✔ Extensible client and resource configuration  
✔ JWT and reference token support  
✔ ASP.NET Core Identity integration support (optional)  
✔ Example in‑memory and EF stores included  

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)  
- Visual Studio 2022 / Visual Studio Code / JetBrains Rider  
- Optional: a database (SQL Server/PostgreSQL) for persisted grants & config stores
