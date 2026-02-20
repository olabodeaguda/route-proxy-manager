FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 80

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
RUN dotnet restore "src/RouterProxyManager/RouterProxyManager.csproj"
RUN dotnet build "src/RouterProxyManager/RouterProxyManager.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "src/RouterProxyManager/RouterProxyManager.csproj" -c Release -o /app/publish 

FROM base AS final
WORKDIR /app

ARG Certificate__Path
ENV Certificate__Path=$Certificate__Path

COPY --from=publish /app/publish .
COPY --from=build /app/certificate.pfx /app/$Certificate__Path
COPY --from=build /app/certificate.crt /usr/local/share/ca-certificates/onnex.crt
RUN update-ca-certificates



ENTRYPOINT ["dotnet", "RouterProxyManager.dll"]
