FROM liquibase/liquibase:5.0.5@sha256:215960c6d9530618ebd13d89fdd350df624b99c6f553d91a8ca4656baea2df1f

USER root
# Bump to rebuild the cached upgrade layer when the image scan finds fixed OS packages.
ARG PACKAGES_REFRESHED=2026-11-30
RUN apt-get update \
 && apt-get upgrade -y --no-install-recommends \
 && rm -rf /var/lib/apt/lists/* /liquibase/bin/lpm
USER liquibase

ADD --chmod=644 https://repo.maven.apache.org/maven2/com/oracle/database/jdbc/ojdbc11/23.6.0.24.10/ojdbc11-23.6.0.24.10.jar /liquibase/lib/ojdbc11.jar

COPY --chmod=a+rX changelog /liquibase/changelog
