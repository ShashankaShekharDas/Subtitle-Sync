sudo apt update && sudo apt full-upgrade -y

echo "Installing dotnet9"
wget https://packages.microsoft.com/config/debian/12/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
sudo dpkg -i packages-microsoft-prod.deb
rm packages-microsoft-prod.deb

sudo apt-get update && \
  sudo apt-get install -y dotnet-sdk-9.0

echo "Installing python3 and pip"
sudo apt install -y python3 python3-pip python3-venv ffmpeg

echo "Creating venv"
python3 -m venv ~/sub-sync

echo "Installing ffsubsync"
~/sub-sync/bin/python -m pip install ffsubsync

echo "To run ffsubsync, run as ~/sub-sync/bin/ffsubsync <arguments>"