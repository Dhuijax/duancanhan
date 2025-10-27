# Deployment Guide

## 🚀 OKX Cosmos Deployment Guide

This guide covers deploying OKX Cosmos to various environments including development, staging, and production.

## 📋 Prerequisites

### System Requirements
- **Node.js**: 18.x or higher
- **.NET**: 8.0 SDK
- **Database**: SQL Server 2019+ or PostgreSQL 13+
- **Memory**: 4GB RAM minimum, 8GB recommended
- **Storage**: 20GB minimum, SSD recommended

### Required Services
- **Redis**: For caching and session storage
- **NGINX**: For reverse proxy and load balancing
- **SSL Certificate**: For HTTPS (Let's Encrypt recommended)

## 🏗️ Architecture Overview

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Load Balancer │    │   Web Server    │    │    Database     │
│     (NGINX)     │───▶│   (Next.js)     │───▶│  (SQL Server)   │
└─────────────────┘    └─────────────────┘    └─────────────────┘
                                │
                                ▼
                       ┌─────────────────┐
                       │   API Server    │
                       │  (.NET Core)    │
                       └─────────────────┘
                                │
                                ▼
                       ┌─────────────────┐
                       │     Redis       │
                       │   (Caching)     │
                       └─────────────────┘
```

## 🔧 Environment Configuration

### Environment Variables

Create environment files for each environment:

#### Frontend (.env.production)
```env
# API Configuration
NEXT_PUBLIC_API_URL=https://api.okxcosmos.com
NEXT_PUBLIC_SIGNALR_URL=https://api.okxcosmos.com/hubs

# Authentication
NEXTAUTH_SECRET=your-super-secret-key-here
NEXTAUTH_URL=https://okxcosmos.com

# Analytics
NEXT_PUBLIC_GA_ID=G-XXXXXXXXXX
NEXT_PUBLIC_HOTJAR_ID=1234567

# Feature Flags
NEXT_PUBLIC_ENABLE_TRADING=true
NEXT_PUBLIC_ENABLE_ANALYTICS=true

# Performance
NEXT_PUBLIC_CDN_URL=https://cdn.okxcosmos.com
```

#### Backend (appsettings.Production.json)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=prod-db.okxcosmos.com;Database=OKXCosmos;Trusted_Connection=false;User Id=okxuser;Password=your-password;Encrypt=true;",
    "Redis": "prod-redis.okxcosmos.com:6379"
  },
  "JwtSettings": {
    "SecretKey": "your-jwt-secret-key-here",
    "Issuer": "OKXCosmos",
    "Audience": "OKXCosmosUsers",
    "ExpiryMinutes": 60
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Cors": {
    "AllowedOrigins": ["https://okxcosmos.com"]
  }
}
```

## 🐳 Docker Deployment

### Docker Compose Setup

Create `docker-compose.prod.yml`:

```yaml
version: '3.8'

services:
  # Frontend
  frontend:
    build:
      context: ./src/nextjs-frontend
      dockerfile: Dockerfile.prod
    ports:
      - "3000:3000"
    environment:
      - NODE_ENV=production
    depends_on:
      - backend
    restart: unless-stopped

  # Backend API
  backend:
    build:
      context: ./src
      dockerfile: Api/Dockerfile
    ports:
      - "5000:80"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
    depends_on:
      - database
      - redis
    restart: unless-stopped

  # Database
  database:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      - ACCEPT_EULA=Y
      - SA_PASSWORD=YourStrong@Passw0rd
    ports:
      - "1433:1433"
    volumes:
      - sqldata:/var/opt/mssql
    restart: unless-stopped

  # Redis Cache
  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    volumes:
      - redisdata:/data
    restart: unless-stopped

  # NGINX Reverse Proxy
  nginx:
    image: nginx:alpine
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - ./nginx.conf:/etc/nginx/nginx.conf
      - ./ssl:/etc/nginx/ssl
    depends_on:
      - frontend
      - backend
    restart: unless-stopped

volumes:
  sqldata:
  redisdata:
```

### Frontend Dockerfile

Create `src/nextjs-frontend/Dockerfile.prod`:

```dockerfile
# Build stage
FROM node:18-alpine AS builder

WORKDIR /app
COPY package*.json ./
RUN npm ci --only=production

COPY . .
RUN npm run build

# Production stage
FROM node:18-alpine AS runner

WORKDIR /app

ENV NODE_ENV production

RUN addgroup --system --gid 1001 nodejs
RUN adduser --system --uid 1001 nextjs

COPY --from=builder /app/public ./public
COPY --from=builder /app/.next/standalone ./
COPY --from=builder /app/.next/static ./.next/static

USER nextjs

EXPOSE 3000

ENV PORT 3000

CMD ["node", "server.js"]
```

### Backend Dockerfile

Create `src/Api/Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["Api/Api.csproj", "Api/"]
COPY ["Shared/Shared.csproj", "Shared/"]
RUN dotnet restore "Api/Api.csproj"
COPY . .
WORKDIR "/src/Api"
RUN dotnet build "Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Api.dll"]
```

## ☁️ Cloud Deployment

### AWS Deployment

#### Using AWS ECS with Fargate

1. **Build and push Docker images**:
```bash
# Build images
docker build -t okx-cosmos-frontend ./src/nextjs-frontend
docker build -t okx-cosmos-backend ./src

# Tag for ECR
docker tag okx-cosmos-frontend:latest 123456789012.dkr.ecr.us-east-1.amazonaws.com/okx-cosmos-frontend:latest
docker tag okx-cosmos-backend:latest 123456789012.dkr.ecr.us-east-1.amazonaws.com/okx-cosmos-backend:latest

# Push to ECR
docker push 123456789012.dkr.ecr.us-east-1.amazonaws.com/okx-cosmos-frontend:latest
docker push 123456789012.dkr.ecr.us-east-1.amazonaws.com/okx-cosmos-backend:latest
```

2. **Create ECS Task Definition**:
```json
{
  "family": "okx-cosmos",
  "networkMode": "awsvpc",
  "requiresCompatibilities": ["FARGATE"],
  "cpu": "1024",
  "memory": "2048",
  "executionRoleArn": "arn:aws:iam::123456789012:role/ecsTaskExecutionRole",
  "containerDefinitions": [
    {
      "name": "frontend",
      "image": "123456789012.dkr.ecr.us-east-1.amazonaws.com/okx-cosmos-frontend:latest",
      "portMappings": [
        {
          "containerPort": 3000,
          "protocol": "tcp"
        }
      ]
    },
    {
      "name": "backend",
      "image": "123456789012.dkr.ecr.us-east-1.amazonaws.com/okx-cosmos-backend:latest",
      "portMappings": [
        {
          "containerPort": 80,
          "protocol": "tcp"
        }
      ]
    }
  ]
}
```

### Azure Deployment

#### Using Azure Container Apps

```bash
# Create resource group
az group create --name okx-cosmos-rg --location eastus

# Create container app environment
az containerapp env create \
  --name okx-cosmos-env \
  --resource-group okx-cosmos-rg \
  --location eastus

# Deploy frontend
az containerapp create \
  --name okx-cosmos-frontend \
  --resource-group okx-cosmos-rg \
  --environment okx-cosmos-env \
  --image okxcosmos.azurecr.io/frontend:latest \
  --target-port 3000 \
  --ingress external

# Deploy backend
az containerapp create \
  --name okx-cosmos-backend \
  --resource-group okx-cosmos-rg \
  --environment okx-cosmos-env \
  --image okxcosmos.azurecr.io/backend:latest \
  --target-port 80 \
  --ingress external
```

### Vercel Deployment (Frontend Only)

1. **Install Vercel CLI**:
```bash
npm i -g vercel
```

2. **Deploy**:
```bash
cd src/nextjs-frontend
vercel --prod
```

3. **Configure Environment Variables** in Vercel dashboard

## 🔧 NGINX Configuration

Create `nginx.conf`:

```nginx
events {
    worker_connections 1024;
}

http {
    upstream frontend {
        server frontend:3000;
    }

    upstream backend {
        server backend:80;
    }

    # Redirect HTTP to HTTPS
    server {
        listen 80;
        server_name okxcosmos.com www.okxcosmos.com;
        return 301 https://$server_name$request_uri;
    }

    # HTTPS Configuration
    server {
        listen 443 ssl http2;
        server_name okxcosmos.com www.okxcosmos.com;

        ssl_certificate /etc/nginx/ssl/cert.pem;
        ssl_certificate_key /etc/nginx/ssl/key.pem;

        # Security headers
        add_header X-Frame-Options DENY;
        add_header X-Content-Type-Options nosniff;
        add_header X-XSS-Protection "1; mode=block";
        add_header Strict-Transport-Security "max-age=31536000; includeSubDomains";

        # Frontend
        location / {
            proxy_pass http://frontend;
            proxy_set_header Host $host;
            proxy_set_header X-Real-IP $remote_addr;
            proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
            proxy_set_header X-Forwarded-Proto $scheme;
        }

        # Backend API
        location /api/ {
            proxy_pass http://backend;
            proxy_set_header Host $host;
            proxy_set_header X-Real-IP $remote_addr;
            proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
            proxy_set_header X-Forwarded-Proto $scheme;
        }

        # SignalR WebSocket
        location /hubs/ {
            proxy_pass http://backend;
            proxy_http_version 1.1;
            proxy_set_header Upgrade $http_upgrade;
            proxy_set_header Connection "upgrade";
            proxy_set_header Host $host;
            proxy_cache_bypass $http_upgrade;
        }
    }
}
```

## 📊 Monitoring & Health Checks

### Health Check Endpoints

#### Frontend Health Check
```typescript
// src/app/api/health/route.ts
export async function GET() {
  return Response.json({
    status: 'healthy',
    timestamp: new Date().toISOString(),
    version: process.env.npm_package_version
  })
}
```

#### Backend Health Check
```csharp
// Api/Controllers/HealthController.cs
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            Status = "Healthy",
            Timestamp = DateTime.UtcNow,
            Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString()
        });
    }
}
```

### Docker Health Checks

Add to docker-compose.yml:

```yaml
services:
  frontend:
    # ... other config
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:3000/api/health"]
      interval: 30s
      timeout: 10s
      retries: 3

  backend:
    # ... other config
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:80/api/health"]
      interval: 30s
      timeout: 10s
      retries: 3
```

## 🔄 CI/CD Pipeline

### GitHub Actions Workflow

Create `.github/workflows/deploy.yml`:

```yaml
name: Deploy to Production

on:
  push:
    branches: [main]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      
      - name: Setup Node.js
        uses: actions/setup-node@v3
        with:
          node-version: '18'
          
      - name: Setup .NET
        uses: actions/setup-dotnet@v3
        with:
          dotnet-version: '8.0'
          
      - name: Run Frontend Tests
        run: |
          cd src/nextjs-frontend
          npm ci
          npm run test
          
      - name: Run Backend Tests
        run: |
          cd src
          dotnet test

  deploy:
    needs: test
    runs-on: ubuntu-latest
    if: github.ref == 'refs/heads/main'
    
    steps:
      - uses: actions/checkout@v3
      
      - name: Deploy to Production
        run: |
          # Your deployment script here
          ./scripts/deploy.sh
```

## 🚀 Deployment Scripts

### Automated Deployment Script

Create `scripts/deploy.sh`:

```bash
#!/bin/bash

set -e

echo "🚀 Starting OKX Cosmos deployment..."

# Build and deploy frontend
echo "📦 Building frontend..."
cd src/nextjs-frontend
npm ci
npm run build

# Build and deploy backend
echo "🔧 Building backend..."
cd ../
dotnet publish -c Release

# Deploy with Docker
echo "🐳 Deploying with Docker..."
docker-compose -f docker-compose.prod.yml up -d --build

# Run database migrations
echo "🗄️ Running database migrations..."
docker-compose exec backend dotnet ef database update

# Health check
echo "🏥 Running health checks..."
sleep 30
curl -f http://localhost/api/health || exit 1

echo "✅ Deployment completed successfully!"
```

## 🔒 Security Considerations

### SSL/TLS Configuration
- Use TLS 1.2 or higher
- Implement HSTS headers
- Use strong cipher suites

### Environment Security
- Store secrets in environment variables
- Use Azure Key Vault or AWS Secrets Manager
- Implement proper CORS policies
- Enable rate limiting

### Database Security
- Use connection string encryption
- Implement database firewall rules
- Regular security updates
- Backup encryption

## 📈 Performance Optimization

### Frontend Optimization
- Enable Next.js static optimization
- Implement proper caching headers
- Use CDN for static assets
- Enable compression (gzip/brotli)

### Backend Optimization
- Implement response caching
- Use connection pooling
- Enable output caching
- Optimize database queries

## 🔄 Rollback Strategy

### Quick Rollback
```bash
# Rollback to previous version
docker-compose -f docker-compose.prod.yml down
docker-compose -f docker-compose.prod.yml up -d --scale frontend=0
docker tag okx-cosmos-frontend:previous okx-cosmos-frontend:latest
docker-compose -f docker-compose.prod.yml up -d
```

### Database Rollback
```bash
# Rollback database migration
docker-compose exec backend dotnet ef database update PreviousMigration
```

## 📋 Post-Deployment Checklist

- [ ] Health checks passing
- [ ] SSL certificate valid
- [ ] Database migrations applied
- [ ] Environment variables configured
- [ ] Monitoring alerts configured
- [ ] Backup systems operational
- [ ] Performance metrics baseline established
- [ ] Security scans completed

## 🆘 Troubleshooting

### Common Issues

1. **Container startup failures**
   - Check logs: `docker-compose logs service-name`
   - Verify environment variables
   - Check resource limits

2. **Database connection issues**
   - Verify connection strings
   - Check network connectivity
   - Validate credentials

3. **SSL certificate issues**
   - Verify certificate validity
   - Check certificate chain
   - Validate domain configuration

### Useful Commands

```bash
# View logs
docker-compose logs -f

# Check container status
docker-compose ps

# Restart services
docker-compose restart service-name

# Scale services
docker-compose up -d --scale frontend=3
```

---

*For additional support, contact the DevOps team or refer to the [troubleshooting guide](../operations/troubleshooting.md).*