# A Linux server with no display: just the .NET runtime and an SSH daemon. Used to prove "SSH into your Uno app".
FROM mcr.microsoft.com/dotnet/runtime:10.0
RUN apt-get update && apt-get install -y --no-install-recommends openssh-server && rm -rf /var/lib/apt/lists/* \
 && mkdir -p /run/sshd && useradd -m -s /bin/bash demo && mkdir -p /home/demo/.ssh
COPY id.pub /home/demo/.ssh/authorized_keys
RUN chown -R demo:demo /home/demo/.ssh && chmod 700 /home/demo/.ssh && chmod 600 /home/demo/.ssh/authorized_keys \
 && sed -i 's/^#\?PasswordAuthentication.*/PasswordAuthentication no/' /etc/ssh/sshd_config
EXPOSE 22
CMD ["/usr/sbin/sshd", "-D", "-e"]
