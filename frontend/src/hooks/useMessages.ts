import { useQuery, useMutation, useQueryClient } from "react-query";
import {
  messageService,
  MessageDto,
  SendMessageDto,
} from "../services/messageService";

export const useMessages = (roomId: string | null) => {
  const queryClient = useQueryClient();

  const {
    data: messages = [],
    isLoading,
    error,
  } = useQuery<MessageDto[]>(
    ["messages", roomId],
    () => {
      if (!roomId) {
        return Promise.resolve([]);
      }
      return messageService.getMessages(roomId);
    },
    {
      refetchInterval: 2000,
      enabled: !!roomId,
    }
  );

  const sendMessageMutation = useMutation(
    (data: SendMessageDto) => messageService.sendMessage(data),
    {
      onSuccess: () => {
        queryClient.invalidateQueries(["messages", roomId]);
      },
    }
  );

  return {
    messages,
    isLoading,
    error,
    sendMessage: sendMessageMutation.mutate,
    isSending: sendMessageMutation.isLoading,
  };
};
