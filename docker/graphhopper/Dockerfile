FROM ghcr.io/graphhopper/graphhopper:latest

COPY graphhopper/config.yml /config/config.yml
COPY graphhopper/car.json /config/car.json
COPY graphhopper/peaceful_car.json /config/peaceful_car.json
COPY graphhopper/balanced_car.json /config/balanced_car.json

CMD ["--config", "/config/config.yml"]
