import { useState } from "react";
import { useRooms } from "../hooks/useRooms";
import { RoomDto } from "../services/roomService";

interface RoomSelectorProps {
  selectedRoomId: string | null;
  onRoomSelect: (roomId: string) => void;
}

const RoomSelector = ({ selectedRoomId, onRoomSelect }: RoomSelectorProps) => {
  const { rooms, isLoading, createRoom, isCreating } = useRooms();
  const [showCreateForm, setShowCreateForm] = useState(false);
  const [roomName, setRoomName] = useState("");
  const [roomDescription, setRoomDescription] = useState("");

  const handleCreateRoom = (e: React.FormEvent) => {
    e.preventDefault();
    if (roomName.trim()) {
      createRoom(
        {
          name: roomName.trim(),
          description: roomDescription.trim(),
        },
        {
          onSuccess: () => {
            setRoomName("");
            setRoomDescription("");
            setShowCreateForm(false);
          },
        }
      );
    }
  };

  if (isLoading) {
    return (
      <div className="p-4 border-r bg-gray-50">
        <div className="text-sm text-gray-500">Loading rooms...</div>
      </div>
    );
  }

  return (
    <div className="w-64 border-r bg-gray-50 flex flex-col h-full">
      <div className="p-4 border-b">
        <h2 className="text-lg font-semibold text-gray-900 mb-2">Rooms</h2>
        <button
          onClick={() => setShowCreateForm(!showCreateForm)}
          className="w-full px-3 py-2 text-sm bg-blue-600 text-white rounded hover:bg-blue-700 transition-colors"
        >
          {showCreateForm ? "Cancel" : "+ New Room"}
        </button>
      </div>

      {showCreateForm && (
        <div className="p-4 border-b bg-white">
          <form onSubmit={handleCreateRoom} className="space-y-2">
            <input
              type="text"
              placeholder="Room name"
              value={roomName}
              onChange={(e) => setRoomName(e.target.value)}
              className="w-full px-3 py-2 text-sm border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
              required
            />
            <textarea
              placeholder="Description (optional)"
              value={roomDescription}
              onChange={(e) => setRoomDescription(e.target.value)}
              className="w-full px-3 py-2 text-sm border rounded focus:outline-none focus:ring-2 focus:ring-blue-500"
              rows={2}
            />
            <button
              type="submit"
              disabled={isCreating}
              className="w-full px-3 py-2 text-sm bg-green-600 text-white rounded hover:bg-green-700 disabled:opacity-50 transition-colors"
            >
              {isCreating ? "Creating..." : "Create"}
            </button>
          </form>
        </div>
      )}

      <div className="flex-1 overflow-y-auto">
        {rooms.length === 0 ? (
          <div className="p-4 text-sm text-gray-500 text-center">
            No rooms yet. Create one to get started!
          </div>
        ) : (
          <div className="p-2">
            {rooms.map((room: RoomDto) => (
              <button
                key={room.id}
                onClick={() => onRoomSelect(room.id)}
                className={`w-full text-left px-3 py-2 mb-1 rounded transition-colors ${
                  selectedRoomId === room.id
                    ? "bg-blue-600 text-white"
                    : "bg-white hover:bg-gray-100 text-gray-900"
                }`}
              >
                <div className="font-medium text-sm">{room.name}</div>
                {room.description && (
                  <div
                    className={`text-xs mt-1 ${
                      selectedRoomId === room.id
                        ? "text-blue-100"
                        : "text-gray-500"
                    }`}
                  >
                    {room.description}
                  </div>
                )}
              </button>
            ))}
          </div>
        )}
      </div>
    </div>
  );
};

export default RoomSelector;
