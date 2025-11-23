import { useQuery, useMutation, useQueryClient } from "react-query";
import { roomService, RoomDto, CreateRoomDto } from "../services/roomService";

export const useRooms = () => {
  const queryClient = useQueryClient();

  const {
    data: rooms = [],
    isLoading,
    error,
  } = useQuery<RoomDto[]>("rooms", roomService.getRooms, {
    staleTime: 60000,
  });

  const createRoomMutation = useMutation(
    (data: CreateRoomDto) => roomService.createRoom(data),
    {
      onSuccess: () => {
        queryClient.invalidateQueries("rooms");
      },
    }
  );

  return {
    rooms,
    isLoading,
    error,
    createRoom: createRoomMutation.mutate,
    isCreating: createRoomMutation.isLoading,
  };
};
