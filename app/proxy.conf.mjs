// Development only: the app is served by Angular and asks the server for everything else. Aspire names the address.
const target = process.env['services__server__http__0'] ?? 'http://localhost:5080';

export default { '/api': { target }, '/app/': { target }, '/decks': { target } };
