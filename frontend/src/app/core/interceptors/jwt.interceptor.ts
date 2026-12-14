import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { apiBaseUrl } from '../config/api-config';
import { AuthService } from '../services/auth.service';

export const jwtInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith('/api')) {
    return next(req);
  }

  const auth = inject(AuthService);
  const token = auth.getToken();
  let apiRequest = req.clone({ url: `${apiBaseUrl}${req.url}` });
  if (token) {
    apiRequest = apiRequest.clone({
      setHeaders: { Authorization: `Bearer ${token}` }
    });
  }
  return next(apiRequest);
};
