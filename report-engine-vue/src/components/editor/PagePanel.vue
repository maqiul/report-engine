<template>
  <div class="property-panel">
    <div class="section-title">页面设置</div>
    <div class="form">
      <fieldset>
        <legend>纸张</legend>
        <label>预设
          <select :value="presetKey" @change="onPreset(($event.target as HTMLSelectElement).value)">
            <option v-for="p in PAPER_PRESETS" :key="p.key" :value="p.key">{{ p.label }}</option>
            <option :value="CUSTOM_PAPER">自定义</option>
          </select>
        </label>
        <div class="grid-2">
          <label>宽 (mm) <input type="number" v-model.number="page.width" min="10" step="1" @change="emit('update')" /></label>
          <label>高 (mm) <input type="number" v-model.number="page.height" min="10" step="1" @change="emit('update')" /></label>
        </div>
        <label>方向
          <select :value="orientation" @change="onOrientation(($event.target as HTMLSelectElement).value)">
            <option value="portrait">纵向</option>
            <option value="landscape">横向</option>
          </select>
        </label>
      </fieldset>

      <fieldset>
        <legend>边距 (mm)</legend>
        <div class="grid-2">
          <label>上 <input type="number" v-model.number="page.margin.top" min="0" step="1" @change="emit('update')" /></label>
          <label>下 <input type="number" v-model.number="page.margin.bottom" min="0" step="1" @change="emit('update')" /></label>
          <label>左 <input type="number" v-model.number="page.margin.left" min="0" step="1" @change="emit('update')" /></label>
          <label>右 <input type="number" v-model.number="page.margin.right" min="0" step="1" @change="emit('update')" /></label>
        </div>
        <div class="hint">元素 x/y 以内容区（边距内）为原点，画布与三端渲染一致。</div>
      </fieldset>

      <div class="hint">多联打印、页面背景色/背景图、水印目前各渲染端都未实现，暂不在此设置。</div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import {
  PAPER_PRESETS, CUSTOM_PAPER, ensurePage, detectPaperPreset,
  applyPaperPreset, currentOrientation, setOrientation, type Orientation
} from './pageSettings'

const props = defineProps<{ template: any }>()
const emit = defineEmits<{ (e: 'update'): void }>()

const page = computed(() => ensurePage(props.template))
const presetKey = computed(() => detectPaperPreset(page.value))
const orientation = computed(() => currentOrientation(page.value))

function onPreset(key: string) {
  applyPaperPreset(page.value, key)
  emit('update')
}

function onOrientation(value: string) {
  setOrientation(page.value, value as Orientation)
  emit('update')
}
</script>

<style scoped>
.property-panel { padding: 12px; }
.section-title { font-size: 11px; font-weight: 600; text-transform: uppercase; letter-spacing: 0.5px; color: var(--fg-muted); margin-bottom: 8px; }
fieldset { border: 1px solid var(--border); border-radius: 4px; padding: 8px 10px 10px; margin-bottom: 10px; }
legend { font-size: 11px; font-weight: 600; color: var(--fg-muted); padding: 0 4px; }
label { display: block; font-size: 11px; color: var(--fg-muted); margin-bottom: 6px; }
.hint { font-size: 11px; color: var(--fg-muted); margin: 2px 0 6px; line-height: 1.5; }
.grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 6px; }
input[type="number"], select {
  display: block; width: 100%; margin-top: 2px; padding: 4px 6px; font-size: 12px;
  border: 1px solid var(--border-strong); border-radius: 3px; background: #fff; color: var(--fg); font-family: inherit;
}
input:focus, select:focus { outline: 1px solid var(--accent); border-color: var(--accent); }
</style>
