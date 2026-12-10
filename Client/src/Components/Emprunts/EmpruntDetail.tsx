import React, { useState, useEffect } from "react";
import { useParams, useNavigate, Link } from "react-router-dom";
import { getEmpruntById, deleteEmprunt } from "../../Api/emprunts";
import { useAuth } from "../../Contexts/AuthContext";

interface EmpruntDetailProps {
  id: number;
  dateEmprunt: string;
  dateRetour: string;
  livre: {
    id: number;
    titre: string;
    auteur: string;
    editeur: string;
  };
  user: {
    id: number;
    username: string;
    email: string;
  };
}

const EmpruntDetail: React.FC = () => {
  const { id } = useParams<{ id: string }>(); // Extract 'id' from URL params
  const [emprunt, setEmprunt] = useState<EmpruntDetailProps | null>(null);
  const [loading, setLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);
  const navigate = useNavigate();
  const { userRole } = useAuth();
  const isAdmin = userRole === "Admin";

  useEffect(() => {
    const fetchData = async () => {
      try {
        const empruntData = await getEmpruntById(Number(id));
        setEmprunt(empruntData);
        setLoading(false);
      } catch (error) {
        if (error instanceof Error) {
          setError(
            "Impossible de charger les détails de l'emprunt : " + error.message,
          );
        } else {
          setError("Impossible de charger les détails de l'emprunt.");
        }
        setLoading(false);
      }
    };
    fetchData();
  }, [id]);

  const formatDate = (dateString: string): string => {
    const options: Intl.DateTimeFormatOptions = {
      day: "numeric",
      month: "long",
      year: "numeric",
    };
    const date = new Date(dateString);
    return date.toLocaleDateString("fr-FR", options);
  };

  const handleDelete = async () => {
    if (!window.confirm("Voulez-vous vraiment supprimer cet emprunt ?")) return;

    try {
      await deleteEmprunt(Number(id));
      navigate("/api/emprunt");
    } catch {
      alert("Erreur lors de la suppression de l'emprunt");
    }
  };

  if (loading) {
    return <p>Chargement...</p>;
  }

  if (error) {
    return <p>Une erreur s'est produite : {error}</p>;
  }

  return (
    <div className="max-w-md mx-auto p-6 bg-white border rounded shadow-md m-5">
      <h1 className="text-2xl font-bold mb-4">Détails de l'emprunt</h1>
      {emprunt && (
        <table className="w-full divide-y divide-gray-200">
          <tbody className="bg-white divide-y divide-gray-200">
            <tr>
              <td className="px-6 py-4 whitespace-nowrap font-medium text-gray-900">
                Date d'emprunt
              </td>
              <td className="px-6 py-4 whitespace-nowrap">
                {formatDate(emprunt.dateEmprunt)}
              </td>
            </tr>
            <tr>
              <td className="px-6 py-4 whitespace-nowrap font-medium text-gray-900">
                Date de retour
              </td>
              <td className="px-6 py-4 whitespace-nowrap">
                {formatDate(emprunt.dateRetour)}
              </td>
            </tr>
            <tr>
              <td className="px-6 py-4 whitespace-nowrap font-medium text-gray-900">
                Livre
              </td>
              <td className="px-6 py-4 whitespace-normal break-words max-w-xs">
                {emprunt.livre.titre} (Auteur: {emprunt.livre.auteur}, Éditeur:{" "}
                {emprunt.livre.editeur})
              </td>
            </tr>
            <tr>
              <td className="px-6 py-4 whitespace-nowrap font-medium text-gray-900">
                Utilisateur
              </td>
              <td className="px-6 py-4 whitespace-nowrap">
                {emprunt.user.username}{" "}
              </td>
            </tr>
          </tbody>
        </table>
      )}

      <div className="flex flex-wrap justify-center gap-2 mt-6">
        <Link
          to="/api/emprunt"
          className="bg-gray-200 hover:bg-gray-300 py-1 px-3 rounded"
        >
          Retour à la liste
        </Link>

        {isAdmin && (
          <>
            <Link
              to={`/api/emprunt/edit/${id}`}
              className="bg-green-500 text-white hover:underline py-1 px-3 rounded"
            >
              Modifier
            </Link>

            <button
              onClick={handleDelete}
              className="bg-red-500 text-white hover:underline py-1 px-3 rounded"
            >
              Supprimer
            </button>
          </>
        )}
      </div>
    </div>
  );
};

export default EmpruntDetail;
