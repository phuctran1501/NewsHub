import { useMutation, useQueryClient } from '@tanstack/react-query'
import { MapPin, RotateCw } from 'lucide-react'
import { useCallback, useRef, useState, type ChangeEvent, type FormEvent } from 'react'
import Cropper, { type Area, type Point } from 'react-easy-crop'
import { Button } from '@/components/common/Button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { toast } from '@/components/ui/toastManager'
import { queryKeys } from '@/lib/queryKeys'
import { toAppClientError } from '@/services/apiClient'
import { companyService } from '@/services/companyService'
import { mediaService } from '@/services/mediaService'
import type { MyCompanyDto } from '@/types/company'
import { getCompanyMonogram } from '@/utils/company'
import { createCroppedAvatarFile } from '@/utils/imageCrop'

interface CompanyProfileEditorCardProps {
  company: MyCompanyDto
}

const MAX_AVATAR_BYTES = 5 * 1024 * 1024

export function CompanyProfileEditorCard({ company }: CompanyProfileEditorCardProps) {
  const queryClient = useQueryClient()
  const fileInputRef = useRef<HTMLInputElement | null>(null)

  const [addressInput, setAddressInput] = useState(company.address ?? '')
  const [cropImageSrc, setCropImageSrc] = useState<string | null>(null)
  const [crop, setCrop] = useState<Point>({ x: 0, y: 0 })
  const [zoom, setZoom] = useState(1)
  const [rotation, setRotation] = useState(0)
  const [croppedAreaPixels, setCroppedAreaPixels] = useState<Area | null>(null)
  const [pendingCloudUrl, setPendingCloudUrl] = useState<string | null>(null)
  const [isUploadingAvatar, setIsUploadingAvatar] = useState(false)

  const updateProfileMutation = useMutation({
    mutationFn: (payload: { avatarUrl?: string | null; address?: string | null }) =>
      companyService.updateCompanyProfile(company.id, payload),
    onSuccess: () => {
      toast.success('Đã cập nhật hồ sơ Tòa soạn', 'Thông tin mới đã được đồng bộ trên toàn hệ thống.')
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.all() })
    },
    onError: (error) => {
      toast.error('Không thể cập nhật hồ sơ Tòa soạn', toAppClientError(error).message)
    },
  })

  const handleCropComplete = useCallback((_croppedArea: Area, croppedPixels: Area) => {
    setCroppedAreaPixels(croppedPixels)
    setPendingCloudUrl(null)
  }, [])

  function handleFileChange(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return

    if (!file.type.startsWith('image/')) {
      toast.error('Định dạng không hợp lệ', 'Vui lòng chọn tệp hình ảnh (JPG, PNG, WebP).')
      return
    }
    if (file.size > MAX_AVATAR_BYTES) {
      toast.error('Ảnh quá dung lượng', 'Ảnh đại diện Tòa soạn không được vượt quá 5MB.')
      return
    }

    const reader = new FileReader()
    reader.onload = () => {
      if (typeof reader.result === 'string') {
        setCrop({ x: 0, y: 0 })
        setZoom(1)
        setRotation(0)
        setCropImageSrc(reader.result)
      }
    }
    reader.readAsDataURL(file)
  }

  async function handleConfirmCropAvatar() {
    if (!cropImageSrc || !croppedAreaPixels) return
    setIsUploadingAvatar(true)
    try {
      let targetUrl = pendingCloudUrl
      if (!targetUrl) {
        const croppedFile = await createCroppedAvatarFile(cropImageSrc, croppedAreaPixels, rotation)
        const uploaded = await mediaService.uploadAvatar(croppedFile)
        targetUrl = uploaded.url
        setPendingCloudUrl(targetUrl)
      }
      await updateProfileMutation.mutateAsync({ avatarUrl: targetUrl })
      setPendingCloudUrl(null)
      setCropImageSrc(null)
    } catch (error) {
      toast.error('Không thể tải ảnh đại diện', toAppClientError(error).message)
    } finally {
      setIsUploadingAvatar(false)
    }
  }

  function handleSaveAddress(event: FormEvent) {
    event.preventDefault()
    updateProfileMutation.mutate({ address: addressInput.trim() })
  }

  const isAddressDirty = addressInput.trim() !== (company.address ?? '').trim()

  return (
    <section
      aria-labelledby="company-profile-editor-heading"
      className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-5 space-y-4"
    >
      <div className="space-y-0.5">
        <h2
          id="company-profile-editor-heading"
          className="text-sm font-bold text-neutral-text-main dark:text-dark-text-main"
        >
          Nhận diện & Địa chỉ Tòa soạn
        </h2>
        <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
          Cập nhật ảnh đại diện và địa chỉ trụ sở hiển thị công khai trên hồ sơ.
        </p>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-5 items-center">
        <div className="flex items-center gap-4">
          {company.avatarUrl ? (
            <img
              src={company.avatarUrl}
              alt={company.name}
              className="h-16 w-16 rounded-xl border border-neutral-border dark:border-dark-border object-cover shrink-0"
            />
          ) : (
            <div
              aria-hidden="true"
              className="flex h-16 w-16 shrink-0 items-center justify-center rounded-xl border border-neutral-border dark:border-dark-border bg-secondary-light dark:bg-secondary/15 text-lg font-bold text-primary dark:text-secondary"
            >
              {getCompanyMonogram(company.name)}
            </div>
          )}

          <div className="space-y-1.5">
            <input
              ref={fileInputRef}
              type="file"
              accept="image/jpeg,image/png,image/webp"
              className="hidden"
              onChange={handleFileChange}
            />
            <div className="flex flex-wrap items-center gap-2">
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() => fileInputRef.current?.click()}
              >
                {company.avatarUrl ? 'Đổi ảnh đại diện' : 'Tải ảnh đại diện'}
              </Button>
              {company.avatarUrl && (
                <Button
                  type="button"
                  variant="ghost"
                  size="sm"
                  disabled={updateProfileMutation.isPending}
                  onClick={() => updateProfileMutation.mutate({ avatarUrl: '' })}
                >
                  Gỡ ảnh
                </Button>
              )}
            </div>
            <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
              JPG, PNG, WebP · Tối đa 5MB
            </p>
          </div>
        </div>

        <form onSubmit={handleSaveAddress} className="space-y-2">
          <label
            htmlFor="company-address-input"
            className="block text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
          >
            Địa chỉ trụ sở Tòa soạn
          </label>
          <div className="flex flex-col sm:flex-row gap-2">
            <div className="relative flex-1">
              <MapPin
                size={15}
                strokeWidth={1.75}
                className="absolute left-3 top-1/2 -translate-y-1/2 text-neutral-text-muted dark:text-dark-text-muted pointer-events-none"
              />
              <input
                id="company-address-input"
                type="text"
                maxLength={300}
                value={addressInput}
                onChange={(event) => setAddressInput(event.target.value)}
                placeholder="VD: Số 245 Nguyễn Thị Minh Khai, Quận 1, TP. Hồ Chí Minh"
                className="w-full h-9 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg pl-9 pr-3 text-xs text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted dark:placeholder:text-dark-text-muted focus:outline-none focus:border-primary dark:focus:border-secondary"
              />
            </div>
            <Button
              type="submit"
              variant="primary"
              size="sm"
              disabled={!isAddressDirty}
              isLoading={updateProfileMutation.isPending}
              className="shrink-0"
            >
              Lưu địa chỉ
            </Button>
          </div>
        </form>
      </div>

      {/* React Easy Crop Modal (1:1) */}
      <Dialog
        open={Boolean(cropImageSrc)}
        onOpenChange={(open) => {
          if (!open && !isUploadingAvatar) setCropImageSrc(null)
        }}
      >
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle>Cắt ảnh đại diện Tòa soạn</DialogTitle>
            <DialogDescription>
              Kéo để căn chỉnh vùng hiển thị 1:1 cho logo / ảnh đại diện của {company.name}.
            </DialogDescription>
          </DialogHeader>

          {cropImageSrc && (
            <div className="space-y-4">
              <div className="relative h-72 w-full overflow-hidden rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg">
                <Cropper
                  image={cropImageSrc}
                  crop={crop}
                  zoom={zoom}
                  rotation={rotation}
                  aspect={1}
                  onCropChange={setCrop}
                  onZoomChange={setZoom}
                  onCropComplete={handleCropComplete}
                />
              </div>

              <div className="flex items-center gap-3">
                <label
                  htmlFor="company-avatar-zoom"
                  className="text-xs font-medium text-neutral-text-muted dark:text-dark-text-muted shrink-0"
                >
                  Phóng to
                </label>
                <input
                  id="company-avatar-zoom"
                  type="range"
                  min={1}
                  max={3}
                  step={0.05}
                  value={zoom}
                  onChange={(event) => setZoom(Number(event.target.value))}
                  className="flex-1 accent-primary"
                />
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => setRotation((r) => (r + 90) % 360)}
                >
                  <span className="inline-flex items-center gap-1.5 whitespace-nowrap">
                    <RotateCw size={14} strokeWidth={1.75} className="shrink-0" />
                    <span>Xoay 90°</span>
                  </span>
                </Button>
              </div>
            </div>
          )}

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={isUploadingAvatar}
              onClick={() => setCropImageSrc(null)}
            >
              Hủy
            </Button>
            <Button
              type="button"
              variant="primary"
              size="sm"
              isLoading={isUploadingAvatar}
              onClick={() => void handleConfirmCropAvatar()}
            >
              Lưu ảnh đại diện
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </section>
  )
}
