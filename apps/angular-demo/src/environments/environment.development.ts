// `nx serve` - relative /api calls go through proxy.conf.json: /api/notifications to
// notification-service (http://localhost:8081), /api/stats to stats-service
// (http://localhost:5015), the rest to java-api (http://localhost:8080)
export const environment = {
  apiUrl: '',
  notificationsApiUrl: '',
  statsApiUrl: '',
  // Same Auth0 application as production; http://localhost:4200/ is an allowed callback URL
  auth0: {
    domain: 'todo-app-todos.eu.auth0.com',
    clientId: 'eVidDv50H7QIzyVYkIMMGJUTdMemENTs',
    audience: 'https://todo-api',
  },
};
