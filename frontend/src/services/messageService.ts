import apiClient from "./api";

export interface MessageDto {
  id: string;
  userId: string;
  userName: string;
  roomId: string;
  roomName: string;
  content: string;
  createdAt: string;
  isBotMessage: boolean;
}

export interface SendMessageDto {
  content: string;
  roomId: string;
}

export const messageService = {
  async getMessages(roomId: string): Promise<MessageDto[]> {
    const response = await apiClient.get<MessageDto[]>("/messages", {
      params: { roomId },
    });
    return response.data;
  },

  async sendMessage(data: SendMessageDto): Promise<MessageDto> {
    const response = await apiClient.post<MessageDto>("/messages", data);
    return response.data;
  },
};
