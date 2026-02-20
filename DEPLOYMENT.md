# Router Proxy Manager - Deployment Guide

## Prerequisites

### Server Requirements
- Ubuntu/Debian Linux server with SSH access
- .NET 10 Runtime installed
- PostgreSQL database (if using external DB)
- sudo privileges for systemd service management

### Azure DevOps Setup
1. **Variable Group**: Create `router-proxy-manager-prod` in Azure DevOps Library
2. **SSH Service Connection**: Configure `router_proxy_server` in Project Settings → Service connections

## Environment Variables

Configure these variables in your Azure DevOps variable group (`router-proxy-manager-prod`):

```yaml
ConnectionStrings__DefaultConnection: "Your PostgreSQL connection string"
ApplicationInsights__ConnectionString: "Your Application Insights connection string"
ASPNETCORE_ENVIRONMENT: "Production"
AllowedHosts: "yourdomain.com,*.yourdomain.com"
SSOSettings__Issuer: "Your SSO issuer URL"
SSOSettings__Audience: "Your SSO audience"
SSOSettings__ClientId: "Your SSO client ID"
SSOSettings__ClientSecret: "Your SSO client secret (mark as secret)"
SSOSettings__Scope: "Your SSO scope"
TOKEN_SIGN_KEY_SECRET: "Your token signing key (mark as secret)"
Certificate__Path: "Path to certificate if needed"
```

## Server Setup

### 1. Install .NET 10 Runtime

```bash
# Add Microsoft package repository
wget https://packages.microsoft.com/config/ubuntu/$(lsb_release -rs)/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
sudo dpkg -i packages-microsoft-prod.deb
rm packages-microsoft-prod.deb

# Install .NET 10 Runtime
sudo apt-get update
sudo apt-get install -y aspnetcore-runtime-10.0
```

### 2. Create Application Directory

```bash
sudo mkdir -p /usr/applications/router-proxy-manager/api
sudo chmod -R 755 /usr/applications/router-proxy-manager
```

### 3. Create Service User (Optional but Recommended)

```bash
# Create a dedicated user for the application
sudo useradd -r -s /bin/false router-proxy-manager

# Set ownership
sudo chown -R router-proxy-manager:router-proxy-manager /usr/applications/router-proxy-manager
```

If you create a service user, uncomment these lines in `router-proxy-manager.service`:
```ini
User=router-proxy-manager
Group=router-proxy-manager
```

### 4. Install Systemd Service

```bash
# Copy the service file to systemd directory
sudo cp deployments/router-proxy-manager.service /etc/systemd/system/

# Reload systemd daemon
sudo systemctl daemon-reload

# Enable the service to start on boot
sudo systemctl enable router-proxy-manager.service
```

### 5. Configure Firewall (if applicable)

```bash
# Allow traffic on port 5000 (or your configured port)
sudo ufw allow 5000/tcp
```

### 6. Configure Reverse Proxy (Nginx example)

If using Nginx as a reverse proxy:

```nginx
server {
    listen 80;
    server_name your-domain.com;

    location / {
        proxy_pass http://localhost:5000;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection keep-alive;
        proxy_set_header Host $host;
        proxy_cache_bypass $http_upgrade;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}
```

## Deployment Process

The Azure Pipeline will automatically:
1. Build and test the application
2. Publish the application
3. Transform appsettings.json with environment variables
4. Copy files to the server via SSH
5. Extract and deploy the application
6. Restart the systemd service

## Manual Deployment (if needed)

### Start the Service
```bash
sudo systemctl start router-proxy-manager.service
```

### Check Service Status
```bash
sudo systemctl status router-proxy-manager.service
```

### View Logs
```bash
# View real-time logs
sudo journalctl -u router-proxy-manager.service -f

# View last 100 lines
sudo journalctl -u router-proxy-manager.service -n 100

# View logs since today
sudo journalctl -u router-proxy-manager.service --since today
```

### Restart the Service
```bash
sudo systemctl restart router-proxy-manager.service
```

### Stop the Service
```bash
sudo systemctl stop router-proxy-manager.service
```

## Health Check

Once deployed, verify the application is running:

```bash
# Check health endpoint
curl http://localhost:5000/health

# Check Swagger UI (in Development environment)
curl http://localhost:5000/swagger
```

## Troubleshooting

### Service won't start
1. Check logs: `sudo journalctl -u router-proxy-manager.service -n 50`
2. Verify .NET runtime is installed: `dotnet --list-runtimes`
3. Check file permissions: `ls -la /usr/applications/router-proxy-manager/api`
4. Verify executable exists: `ls -la /usr/applications/router-proxy-manager/api/RouterProxyManager`

### Database connection issues
1. Verify connection string in environment variables
2. Check database is accessible from the server
3. Verify database migrations have run

### Port already in use
```bash
# Find process using port 5000
sudo lsof -i :5000

# Kill process if needed
sudo kill -9 <PID>
```

### Permission denied errors
```bash
# Set correct ownership
sudo chown -R router-proxy-manager:router-proxy-manager /usr/applications/router-proxy-manager

# Set correct permissions
sudo chmod -R 755 /usr/applications/router-proxy-manager
sudo chmod +x /usr/applications/router-proxy-manager/api/RouterProxyManager
```

## Rollback

To rollback to a previous version:
1. Keep a backup of the previous deployment directory
2. Stop the service: `sudo systemctl stop router-proxy-manager.service`
3. Replace files with backup
4. Start the service: `sudo systemctl start router-proxy-manager.service`

## Monitoring

- **Application Insights**: Monitor application performance and errors
- **Systemd Logs**: Use `journalctl` for application logs
- **Health Endpoint**: Monitor `/health` endpoint for application status
- **Reverse Proxy Logs**: Check Nginx/Apache logs for HTTP traffic

## Security Recommendations

1. Use a dedicated service user (not root)
2. Keep secrets in Azure DevOps variable group (marked as secret)
3. Use HTTPS with valid SSL certificates
4. Restrict SSH access to deployment server
5. Keep .NET runtime updated with security patches
6. Configure firewall rules appropriately
7. Regular backup of database and configuration
