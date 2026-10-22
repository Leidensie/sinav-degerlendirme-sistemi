import { Card } from '@/components/ui/Card'

export function YakindaSayfasi({ baslik }: { baslik: string }) {
  return (
    <div className="space-y-4">
      <h1 className="text-xl font-semibold">{baslik}</h1>
      <Card>
        <p className="text-sm text-gray-600">Bu bölüm yönetim paneli aşamasında eklenecek.</p>
      </Card>
    </div>
  )
}
