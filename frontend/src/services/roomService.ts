import apiClient from "./api";

export interface RoomDto {
  id: string;
  name: string;
  description: string;
  createdAt: string;
}

export interface CreateRoomDto {
  name: string;
  description: string;
}

export const roomService = {
  async getRooms(): Promise<RoomDto[]> {
    const response = await apiClient.get<RoomDto[]>("/rooms");
    return response.data;
  },

  async getRoomById(id: string): Promise<RoomDto> {
    const response = await apiClient.get<RoomDto>(`/rooms/${id}`);
    return response.data;
  },

  async createRoom(data: CreateRoomDto): Promise<RoomDto> {
    const response = await apiClient.post<RoomDto>("/rooms", data);
    return response.data;
  },
};
