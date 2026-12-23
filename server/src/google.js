import { GoogleAuth, OAuth2Client } from 'google-auth-library';

const API = 'https://androidpublisher.googleapis.com/androidpublisher/v3/applications/';
const PATIENCE = 8000;
/** Everybody waits for the same certificates, so a cut must be noticed soon. The library tries again by itself. */
export const CERTIFICATES = { transporterOptions: { timeout: 3000 } };

/** Google signs who the player is. The token must have been made for BERNEOX and not for another app. */
export function createIdentity(clientId, client = new OAuth2Client(CERTIFICATES)) {
  let asking;
  // The library keeps them for the hours that Google says. Whoever comes meanwhile waits for the same answer.
  const certificates = () => asking ??= client.getFederatedSignonCertsAsync().finally(() => { asking = null; });
  return async idToken => {
    // When Google does not answer it is not the player's fault: this fails, and the phone tries again.
    const { certs } = await certificates();
    try {
      return (await client.verifySignedJwtWithCertsAsync(idToken, certs, clientId, client.issuers)).getPayload()?.sub ?? null;
    } catch {
      return null;
    }
  };
}

/** Google Play. It signs in with the service account of the server: there is no key in any file. */
export function createPlay(packageName, auth = new GoogleAuth({ scopes: ['https://www.googleapis.com/auth/androidpublisher'] })) {
  const root = API + encodeURIComponent(packageName) + '/purchases/';
  /** @returns null when Google does not know that purchase, or it belongs to another app. */
  const ask = async request => {
    try {
      return (await auth.request({ timeout: PATIENCE, ...request })).data;
    } catch (error) {
      if ([400, 404, 410].includes(error.response?.status)) return null;
      throw error;
    }
  };
  return {
    purchase: token => ask({ url: root + 'productsv2/tokens/' + encodeURIComponent(token) }),
    /** Doing it again is not a failure: Google answers that there is nothing left to finish. */
    consume: (product, token) => ask({ method: 'POST', url: `${root}products/${encodeURIComponent(product)}/tokens/${encodeURIComponent(token)}:consume` })
  };
}
