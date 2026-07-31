export interface SessionUser {
  userId?: string;
  userName?: string;
  email?: string;
  displayName?: string;
  roles?: string[];
  permissions?: string[];
  homeState?: string;
}

export interface AuthLoginResponse {
  token?: string;
  refreshToken?: string;
  requiresMfa?: boolean;
  challengeId?: string;
  userId?: string;
  userName?: string;
  email?: string;
  displayName?: string;
  roles?: string[];
  permissions?: string[];
  homeState?: string;
}

export interface PagedResult<T> {
  items: T[];
  total: number;
  stats?: { [key: string]: number };
}
