import axios from "axios";

const API_BASE_URL =
  typeof process !== "undefined"
    ? process.env.VITE_API_URL || "http://localhost:5000/api"
    : (import.meta as any).env.VITE_API_URL || "http://localhost:5000/api";

const ApiClient = () => {
  const defaultOptions = {
    baseURL: API_BASE_URL,
  };
  const instance = axios.create(defaultOptions);

  instance.interceptors.request.use((config) => {
    const token = localStorage.getItem("token");
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  });

  instance.interceptors.response.use(
    (response) => response,
    (error) => {
      if (error.response?.status === 401) {
        const token = localStorage.getItem("token");
        const isAuthEndpoint = error.config?.url?.includes("/auth/");

        if (token && !isAuthEndpoint) {
          localStorage.removeItem("token");
          localStorage.removeItem("userId");
          localStorage.removeItem("userName");
          window.location.href = "/login";
        }
      }
      return Promise.reject(error);
    }
  );

  return instance;
};

export default ApiClient();
