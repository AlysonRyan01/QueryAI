import { Link } from 'react-router';
import { MessageSquare } from 'lucide-react';
import EmptyState from '../../components/EmptyState.jsx';

export default function Missing({ title, description, link }) {
  return (
    <EmptyState icon={MessageSquare} title={title} description={description}>
      {link && <Link to={link.to}>{link.label}</Link>}
    </EmptyState>
  );
}
