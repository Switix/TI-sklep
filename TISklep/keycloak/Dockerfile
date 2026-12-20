FROM quay.io/keycloak/keycloak:26.0 AS builder

ENV KC_DB=postgres
ENV KC_CACHE=local
ENV KC_HTTP_RELATIVE_PATH=/
RUN /opt/keycloak/bin/kc.sh build

FROM quay.io/keycloak/keycloak:26.0

COPY --from=builder /opt/keycloak/ /opt/keycloak/
COPY --chown=keycloak:root keycloak/TI-sklep-realm.json /opt/keycloak/data/import/TI-sklep-realm.json
COPY --chown=keycloak:root keycloak/entrypoint.sh /opt/keycloak/entrypoint.sh

USER root
RUN chmod +x /opt/keycloak/entrypoint.sh
USER keycloak

EXPOSE 8080
ENTRYPOINT ["/opt/keycloak/entrypoint.sh"]
