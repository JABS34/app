import { GoogleAuth, OAuth2Client } from 'google-auth-library';

const API = 'https://androidpublisher.googleapis.com/androidpublisher/v3/applications/';

/** Google signs who the player is. The token must have been made for BERNEOX and not for another app. */
export function createIdentity(clientId) {
  const client = new OAuth2Client();
  return async idToken => {
    try {
      const ticket = await client.verifyIdToken({ idToken, audience: clientId });
      return ticket.getPayload()?.sub ?? null;
    } catch {
      return null;
    }
  };
}

/** Google Play. It signs in with the service account of the server: there is no key in any file. */
export function createPlay(packageName, auth = new GoogleAuth({ scopes: ['https://www.googleapis.com/auth/androidpublisher'] })) {
  const root = API + encodeURIComponent(packageName) + '/purchases/';
  return {
    async purchase(token) {
      try {
        return (await auth.request({ url: root + 'productsv2/tokens/' + encodeURIComponent(token) })).data;
      } catch (error) {
        // Google does not know that purchase, or it belongs to another app.
        if ([400, 404, 410].includes(error.response?.status)) return null;
        throw error;
      }
    },
    consume: (product, token) =>
      auth.request({ method: 'POST', url: `${root}products/${encodeURIComponent(product)}/tokens/${encodeURIComponent(token)}:consume` })
  };
}
