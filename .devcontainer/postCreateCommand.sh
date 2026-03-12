#!/bin/bash

sudo dotnet workload update
sudo dotnet workload install aspire

sudo dotnet dev-certs https --clean
sudo dotnet dev-certs https --trust

echo -e "\nInstalling Starship\n"
echo -e "\n"

curl -sS https://starship.rs/install.sh | sh -s -- -y && echo 'eval "$(starship init bash)"' >> ~/.bashrc && echo 'eval "$(starship init zsh)"' >> ~/.zshrc

echo -e "\n"
echo "Done installing Starship"

echo "Installing xdg-utils"
sudo apt-get update && sudo apt-get upgrade -y
sudo apt-get install -y xdg-utils

echo "Installing net-tools"
sudo apt-get update && sudo apt-get install -y net-tools
netstat -tulnp | grep 4200

echo -e "\nUpdating apt-get\n"
echo -e "\n"

# Update apt-get
sudo apt-get update -y
