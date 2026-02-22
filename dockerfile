FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base

# Install Kerberos and curl for health checks
RUN apt-get update && apt-get install -y \
    libkrb5-3 \
    curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
RUN curl -fsSL https://deb.nodesource.com/setup_18.x | bash - && apt-get install -y nodejs

# Create SSL certificate
RUN mkdir /app && \
    openssl req -newkey rsa:2048 -nodes -keyout /app/certificate.key -x509 -days 365 -out /app/certificate.crt -subj "/C=NG/ST=Lagos/L=Lagos/O=Onnex/CN=onnexSoft.com"

ARG TOKEN_SIGN_KEY_SECRET
ENV TOKEN_SIGN_KEY_SECRET=$TOKEN_SIGN_KEY_SECRET

# Combine key and certificate into a .pfx file
RUN openssl pkcs12 -export -out /app/certificate.pfx -inkey /app/certificate.key -in /app/certificate.crt -passout pass:$TOKEN_SIGN_KEY_SECRET

# Remove the private key but keep the certificate for installation in the final image
RUN rm /app/certificate.key

WORKDIR /src

COPY . .

WORKDIR /src
RUN dotnet restore "src/RouterProxyManager.csproj"
RUN dotnet build "src/RouterProxyManager.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "src/RouterProxyManager.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app

# Create cert directory
RUN mkdir -p /app/cert

COPY --from=publish /app/publish .
COPY --from=build /app/certificate.pfx /app/cert/certificate.pfx
COPY --from=build /app/certificate.crt /usr/local/share/ca-certificates/onnex.crt
RUN update-ca-certificates

ENTRYPOINT ["dotnet", "RouterProxyManager.dll"]
