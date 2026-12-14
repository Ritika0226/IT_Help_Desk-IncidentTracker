declare const __API_URL__: string | undefined;

export const apiBaseUrl =
  typeof __API_URL__ === 'string' ? __API_URL__.replace(/\/+$/, '') : '';

export function apiUrl(path: string): string {
  return `${apiBaseUrl}${path}`;
}
