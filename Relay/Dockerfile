FROM node:22-alpine
WORKDIR /app
COPY relay-core.mjs start-relay.mjs packet-codec.mjs ./
USER node
EXPOSE 7778/udp
CMD ["node", "start-relay.mjs"]
