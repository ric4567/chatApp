import apiClient from "./api";

export interface RegisterDto {
  userName: string;
  email: string;
  password: string;
}

export interface LoginDto {
  userName: string;
  password: string;
}

export interface AuthResponse {
  token: string;
  userId: string;
  userName: string;
}

export const authService = {
  async register(data: RegisterDto): Promise<AuthResponse> {
    const response = await apiClient.post<AuthResponse>("/auth/register", data);
    return response.data;
  },

  async login(data: LoginDto): Promise<AuthResponse> {
    const response = await apiClient.post<AuthResponse>("/auth/login", data);
    return response.data;
  },
};
